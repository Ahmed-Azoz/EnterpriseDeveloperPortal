using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.SavedOperations;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Allows authenticated users to save, retrieve, and manage SQL queries
/// and API requests they want to reuse.
/// Only metadata is stored — never passwords, tokens, or decrypted secrets.
/// </summary>
[Authorize]
[Route("api/saved-operations")]
[ApiController]
public class SavedOperationsController : ControllerBase
{
    private readonly ISavedOperationRepository _repo;
    private readonly ICurrentUserService       _currentUser;

    public SavedOperationsController(ISavedOperationRepository repo, ICurrentUserService currentUser)
    {
        _repo        = repo;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var items = await _repo.GetByUserAsync(_currentUser.UserId.Value, ct);
        return Ok(items);
    }

    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites(CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var items = await _repo.GetFavoritesByUserAsync(_currentUser.UserId.Value, ct);
        return Ok(items);
    }

    [HttpGet("recent")]
    public async Task<IActionResult> GetRecent(int count = 10, CancellationToken ct = default)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var items = await _repo.GetRecentByUserAsync(_currentUser.UserId.Value, count, ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromBody] SavedOperation operation, CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();

        // Safety: strip any secret-looking fields by re-constructing from known-safe properties
        var safe = new SavedOperation
        {
            UserId        = _currentUser.UserId.Value,
            Type          = operation.Type,
            ProjectId     = operation.ProjectId,
            EnvironmentId = operation.EnvironmentId,
            Name          = operation.Name?.Trim() ?? "Untitled",
            OperationData = operation.OperationData,
            IsFavorite    = operation.IsFavorite,
            CreatedAt     = DateTime.UtcNow,
        };

        await _repo.AddAsync(safe, ct);
        return Ok(safe);
    }

    [HttpPatch("{id:guid}/favorite")]
    public async Task<IActionResult> ToggleFavorite(Guid id, CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var op = await _repo.GetByIdAsync(id, ct);
        if (op is null || op.UserId != _currentUser.UserId) return NotFound();
        op.IsFavorite = !op.IsFavorite;
        await _repo.UpdateAsync(op, ct);
        return Ok(new { isFavorite = op.IsFavorite });
    }

    [HttpPatch("{id:guid}/touch")]
    public async Task<IActionResult> Touch(Guid id, CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var op = await _repo.GetByIdAsync(id, ct);
        if (op is null || op.UserId != _currentUser.UserId) return NotFound();
        op.LastUsedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(op, ct);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        var op = await _repo.GetByIdAsync(id, ct);
        if (op is null || op.UserId != _currentUser.UserId) return NotFound();
        await _repo.DeleteAsync(id, ct);
        return NoContent();
    }
}
