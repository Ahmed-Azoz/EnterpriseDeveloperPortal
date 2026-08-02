using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.DeleteSetting;
using EnterpriseDeveloperPortal.Application.Administration.Queries.GetAllSettings;
using EnterpriseDeveloperPortal.Application.Administration.Queries.GetSettingById;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
[Authorize]
public class AdministrationController : ControllerBase
{
    private readonly IMediator _mediator;

    public AdministrationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetAllSettingsQuery());
        return Ok(result);
    }

    [HttpGet("settings/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var dto = await _mediator.Send(new GetSettingByIdQuery(id));
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    [HttpPost("settings")]
    public async Task<IActionResult> Create([FromBody] CreateSettingCommand command)
    {
        var result = await _mediator.Send(command);
        if (!result.Succeeded) return BadRequest(result);
        return CreatedAtAction(nameof(Get), new { id = result.Value!.Id, version = "1.0" }, result);
    }

    [HttpPut("settings/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSettingCommand command)
    {
        if (id != command.Id) return BadRequest(Result.Failure("Mismatched id"));
        var result = await _mediator.Send(command);
        if (!result.Succeeded) return NotFound(result);
        return NoContent();
    }

    [HttpDelete("settings/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteSettingCommand(id));
        if (!result.Succeeded) return NotFound(result);
        return NoContent();
    }
}
