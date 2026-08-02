using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Commands.ExecuteApi;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>Provides the API explorer UI and its supporting JSON endpoints for loading Swagger specs and executing operations.</summary>
[Authorize]
public class ApiExplorerController : Controller
{
    private readonly IMediator _mediator;

    /// <summary>Initialises the controller with required services.</summary>
    public ApiExplorerController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());

        // Map DTOs → domain entities so the existing view's @model ApiExplorerIndexModel is satisfied.
        var vm = new ApiExplorerIndexModel
        {
            Projects = projects.Select(p => new EnterpriseDeveloperPortal.Domain.Entities.Project
            {
                Id          = p.Id,
                Name        = p.Name,
                Description = p.Description,
                CategoryId  = p.CategoryId
            }).ToList()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> GetControllers(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return Json(Array.Empty<string>());
        var result = await _mediator.Send(new ReadSwaggerQuery(url));
        if (!result.Succeeded || result.Value is null) return Json(Array.Empty<string>());
        var paths = result.Value.Operations.Select(o => o.Path).Distinct().ToArray();
        return Json(paths);
    }

    [HttpGet]
    public async Task<IActionResult> GetOperations(string url, string path)
    {
        if (string.IsNullOrWhiteSpace(url)) return Json(Array.Empty<object>());
        var result = await _mediator.Send(new ReadSwaggerQuery(url));
        if (!result.Succeeded || result.Value is null) return Json(Array.Empty<object>());
        var ops = result.Value.Operations.Where(o => o.Path == path).ToArray();
        return Json(ops);
    }

    /// <summary>
    /// Executes an API operation. Validated by the global antiforgery filter — callers must
    /// include the X-XSRF-TOKEN header (read from the page meta tag).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Execute([FromBody] ApiExecuteRequest request)
    {
        var result = await _mediator.Send(
            new ExecuteApiCommand(request.SwaggerUrl, request.Path, request.OperationId, request.QueryParameters));
        if (!result.Succeeded)
            return BadRequest(new { error = result.Errors.FirstOrDefault() ?? "Execution failed" });
        return Ok(new { raw = result.Value });
    }
}
