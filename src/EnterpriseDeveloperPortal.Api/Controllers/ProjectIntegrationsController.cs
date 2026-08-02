using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProjectIntegration;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{projectId:guid}/[controller]")]
[Authorize]
public class ProjectIntegrationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectIntegrationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Result<ProjectIntegrationDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] CreateProjectIntegrationCommand command)
    {
        if (projectId != command.ProjectId) return BadRequest(Result.Failure("Mismatched project id"));
        var result = await _mediator.Send(command);
        if (!result.Succeeded) return BadRequest(result);
        return CreatedAtAction(nameof(GetAll), new { projectId = command.ProjectId, version = "1.0" }, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(Result<IReadOnlyList<ProjectIntegrationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(Guid projectId)
    {
        var result = await _mediator.Send(new GetProjectIntegrationsQuery(projectId));
        return Ok(result);
    }
}
