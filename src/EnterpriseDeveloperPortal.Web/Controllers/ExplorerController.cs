using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>Provides the dynamic database explorer UI and its supporting JSON endpoints.</summary>
[Authorize]
public class ExplorerController : Controller
{
    private readonly IMediator            _mediator;
    private readonly IDynamicQueryService _dynamicQuery;

    // Entity names exposed to the UI — must match keys in DynamicQueryService.EntityRegistry.
    private static readonly string[] KnownEntities =
    {
        "Category", "Project", "ProjectIntegration",
        "Setting",  "Permission", "Role", "Audit"
    };

    /// <summary>Initialises the controller with required services.</summary>
    public ExplorerController(IMediator mediator, IDynamicQueryService dynamicQuery)
    {
        _mediator     = mediator;
        _dynamicQuery = dynamicQuery;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        // Map to domain entities so the existing view's @model is satisfied.
        var domainProjects = projects
            .Select(p => new EnterpriseDeveloperPortal.Domain.Entities.Project
            {
                Id          = p.Id,
                Name        = p.Name,
                Description = p.Description,
                CategoryId  = p.CategoryId
            })
            .ToList();
        var vm = new ExplorerIndexViewModel { Projects = domainProjects };
        return View(vm);
    }

    [HttpGet]
    public IActionResult GetTables(Guid projectId)
    {
        return Json(KnownEntities);
    }

    /// <summary>
    /// Executes a dynamic query. Validated by the global antiforgery filter — callers must
    /// include the X-XSRF-TOKEN header (read from the page meta tag).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Execute([FromBody] ExplorerRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TableName))
            return BadRequest(new { error = "TableName is required." });

        var queryRequest = new ExplorerQueryRequest
        {
            EntityName = request.TableName,
            Filter     = request.ConditionGroup,
            Pagination = new Pagination { Page = request.Page, PageSize = request.PageSize }
        };

        var result = await _dynamicQuery.QueryAsync(queryRequest, cancellationToken);
        if (!result.Succeeded)
            return BadRequest(new { error = result.Errors.FirstOrDefault() ?? "Query failed." });

        return Json(result.Value);
    }
}
