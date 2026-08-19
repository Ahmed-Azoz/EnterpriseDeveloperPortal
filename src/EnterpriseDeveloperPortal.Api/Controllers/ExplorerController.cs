using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Authorization;
using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using EnterpriseDeveloperPortal.Application.Explorer;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/explorer")]
[Authorize]
public class ExplorerController : ControllerBase
{
    private readonly IDynamicQueryService  _svc;
    private readonly IAuthorizationEngine  _authEngine;

    public ExplorerController(IDynamicQueryService svc, IAuthorizationEngine authEngine)
    {
        _svc        = svc;
        _authEngine  = authEngine;
    }

    /// <summary>Query any registered entity by name with optional filter, sort and pagination.</summary>
    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] ExplorerQueryRequest request, CancellationToken cancellationToken)
    {
        var authResult = await AuthorizeEntityAsync(request.EntityName, "SELECT", cancellationToken);
        if (!authResult.IsAllowed) return StatusCode(403, new { error = authResult.Reason });

        var result = await _svc.QueryAsync(request, cancellationToken);
        if (!result.Succeeded) return Forbid();
        return Ok(result.Value);
    }

    /// <summary>Bulk-update records matching the filter.</summary>
    [HttpPost("update")]
    public async Task<IActionResult> Update(
        [FromBody] ExplorerQueryRequest request,
        [FromQuery] Dictionary<string, object?> updates,
        CancellationToken cancellationToken)
    {
        var authResult = await AuthorizeEntityAsync(request.EntityName, "UPDATE", cancellationToken);
        if (!authResult.IsAllowed) return StatusCode(403, new { error = authResult.Reason });

        var result = await _svc.ExecuteUpdateAsync(request, updates, cancellationToken);
        if (!result.Succeeded) return Forbid();
        return Ok(new { affected = result.Value });
    }

    /// <summary>Bulk-delete records matching the filter.</summary>
    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] ExplorerQueryRequest request, CancellationToken cancellationToken)
    {
        var authResult = await AuthorizeEntityAsync(request.EntityName, "DELETE", cancellationToken);
        if (!authResult.IsAllowed) return StatusCode(403, new { error = authResult.Reason });

        var result = await _svc.ExecuteDeleteAsync(request, cancellationToken);
        if (!result.Succeeded) return Forbid();
        return Ok(new { affected = result.Value });
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private Task<Application.Authorization.AuthorizationResult> AuthorizeEntityAsync(
        string entity, string operation, CancellationToken ct)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value is { } s && Guid.TryParse(s, out var uid)
            ? uid : (Guid?)null;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? User.Identity?.Name;

        var roles = User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        return _authEngine.EvaluateAsync(new AuthorizationRequest
        {
            UserId        = userId,
            UserName      = userName,
            IdentityRoles = roles,
            Operation     = operation,
            ResourceType  = "Table",
            ResourceName  = entity,
            ProjectId     = null,
            EnvironmentId = null,
        }, ct);
    }
}
