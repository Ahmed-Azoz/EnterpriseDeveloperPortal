using MediatR;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/explorer")]
public class ExplorerController : ControllerBase
{
    private readonly EnterpriseDeveloperPortal.Application.Explorer.IDynamicQueryService _svc;

    public ExplorerController(EnterpriseDeveloperPortal.Application.Explorer.IDynamicQueryService svc)
    {
        _svc = svc;
    }

    [HttpPost("query")]
    public async Task<IActionResult> Query<TDto>([FromBody] QueryRequest<TDto> request) where TDto : class
    {
        var result = await _svc.QueryAsync(request);
        if (!result.Succeeded) return Forbid();
        return Ok(result);
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update<TDto>([FromBody] QueryRequest<TDto> request, [FromQuery] Dictionary<string, object?> updates) where TDto : class
    {
        var result = await _svc.ExecuteUpdateAsync(request, updates);
        if (!result.Succeeded) return Forbid();
        return Ok(result);
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete<TDto>([FromBody] QueryRequest<TDto> request) where TDto : class
    {
        var result = await _svc.ExecuteDeleteAsync(request);
        if (!result.Succeeded) return Forbid();
        return Ok(result);
    }
}
