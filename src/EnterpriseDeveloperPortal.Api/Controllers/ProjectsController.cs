using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategory;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Category endpoints moved to CategoriesController

    [HttpPost]
    public async Task<ActionResult<ProjectDto>> CreateProject([FromBody] CreateProjectCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetProject), new { id = result.Id, version = "1.0" }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectDto?>> GetProject(Guid id)
    {
        var result = await _mediator.Send(new GetProjectQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }
}
