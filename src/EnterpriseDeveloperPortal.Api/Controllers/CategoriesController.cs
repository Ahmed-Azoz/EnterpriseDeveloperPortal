using MediatR;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteCategory;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategory;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;

namespace EnterpriseDeveloperPortal.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CategoriesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a new category.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Result<CategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryCommand command)
    {
        var result = await _mediator.Send(command);
        if (!result.Succeeded)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id, version = "1.0" }, result);
    }

    /// <summary>
    /// Get a category by id.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Result<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetCategoryQuery(id));
        if (!result.Succeeded)
            return NotFound(result);
        return Ok(result);
    }

    /// <summary>
    /// Get all categories.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(Result<IReadOnlyList<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetCategoriesQuery());
        return Ok(result);
    }

    /// <summary>
    /// Update a category.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryCommand command)
    {
        if (id != command.Id) return BadRequest(Result.Failure("Mismatching id"));
        var result = await _mediator.Send(command);
        if (!result.Succeeded) return NotFound(result);
        return NoContent();
    }

    /// <summary>
    /// Delete a category.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteCategoryCommand(id));
        if (!result.Succeeded) return NotFound(result);
        return NoContent();
    }
}
