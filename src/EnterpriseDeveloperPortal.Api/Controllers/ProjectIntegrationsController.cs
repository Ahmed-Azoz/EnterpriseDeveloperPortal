using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectDetails;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Api.Controllers;

/// <summary>
/// Exposes per-project environment details (database connection, API configuration, feature flags)
/// over the REST API.  Replaces the previous free-form ProjectIntegrations endpoint.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{projectId:guid}/environments")]
[Authorize]
public class ProjectEnvironmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectEnvironmentsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Returns the full details for a project including both environments.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(Result<ProjectDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(Guid projectId)
    {
        var dto = await _mediator.Send(new GetProjectDetailsQuery(projectId));
        if (dto is null) return NotFound();
        return Ok(Result<ProjectDetailsDto>.Success(dto));
    }

    /// <summary>Returns details for a single environment by its own ID.</summary>
    [HttpGet("{environmentId:guid}")]
    [ProducesResponseType(typeof(Result<ProjectEnvironmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid projectId, Guid environmentId)
    {
        var dto = await _mediator.Send(new GetProjectDetailsQuery(projectId));
        if (dto is null) return NotFound();
        var env = dto.Environments.FirstOrDefault(e => e.Id == environmentId);
        if (env is null) return NotFound();
        return Ok(Result<ProjectEnvironmentDto>.Success(env));
    }
}
