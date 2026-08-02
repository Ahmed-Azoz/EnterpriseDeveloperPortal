using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Explorer;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/explorer")]
[Authorize]
public class ExplorerController : ControllerBase
{
    private readonly IDynamicQueryService _svc;

    public ExplorerController(IDynamicQueryService svc)
    {
        _svc = svc;
    }

    /// <summary>Query any registered entity by name with optional filter, sort and pagination.</summary>
    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] ExplorerQueryRequest request, CancellationToken cancellationToken)
    {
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
        var result = await _svc.ExecuteUpdateAsync(request, updates, cancellationToken);
        if (!result.Succeeded) return Forbid();
        return Ok(new { affected = result.Value });
    }

    /// <summary>Bulk-delete records matching the filter.</summary>
    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] ExplorerQueryRequest request, CancellationToken cancellationToken)
    {
        var result = await _svc.ExecuteDeleteAsync(request, cancellationToken);
        if (!result.Succeeded) return Forbid();
        return Ok(new { affected = result.Value });
    }
}
