using Microsoft.AspNetCore.Mvc;
using MediatR;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.DeleteSetting;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
public class AdministrationController : ControllerBase
{
    private readonly EnterpriseDeveloperPortal.Application.Administration.Interfaces.ISettingRepository _repo;
    private readonly IMediator _mediator;

    public AdministrationController(EnterpriseDeveloperPortal.Application.Administration.Interfaces.ISettingRepository repo, IMediator mediator)
    {
        _repo = repo;
        _mediator = mediator;
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetAll()
    {
        var list = await _repo.GetAllAsync();
        return Ok(list.Select(s => new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Description = s.Description }));
    }

    [HttpGet("settings/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var s = await _repo.GetByIdAsync(id);
        if (s == null) return NotFound();
        return Ok(new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Description = s.Description });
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
