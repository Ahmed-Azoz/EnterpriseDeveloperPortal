using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;
using EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteProject;
using EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateProject;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

[Authorize]
public class ProjectsController : Controller
{
    private readonly IMediator _mediator;

    public ProjectsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _mediator.Send(new GetCategoriesQuery());
        ViewBag.Categories = categories.Succeeded
            ? categories.Value!
            : (IReadOnlyList<Application.Projects.Dtos.CategoryDto>)Array.Empty<Application.Projects.Dtos.CategoryDto>();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ListData()
    {
        var projects   = await _mediator.Send(new GetAllProjectsQuery());
        var categories = await _mediator.Send(new GetCategoriesQuery());
        var catMap     = categories.Succeeded
            ? categories.Value!.ToDictionary(c => c.Id, c => c.Name)
            : new Dictionary<Guid, string>();

        var data = projects.Select(p => new
        {
            id          = p.Id,
            name        = p.Name,
            category    = catMap.TryGetValue(p.CategoryId, out var cn) ? cn : string.Empty,
            description = p.Description
        });
        return Json(new { data });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm   = new ProjectEditViewModel();
        var cats = await _mediator.Send(new GetCategoriesQuery());
        vm.Categories = cats.Succeeded
            ? cats.Value!.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList()
            : new List<CategoryOption>();
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] ProjectEditViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var created = await _mediator.Send(new CreateProjectCommand(vm.Name, vm.Description, vm.CategoryId));
        // CreateProjectCommand returns the created ProjectDto directly; surface its ID so the
        // client can navigate or update its list without issuing a second request.
        return Ok(new { success = true, message = "Project created", id = created.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var p = await _mediator.Send(new GetProjectQuery(id));
        if (p is null) return NotFound();
        var cats = await _mediator.Send(new GetCategoriesQuery());
        var vm = new ProjectEditViewModel
        {
            Id          = p.Id,
            Name        = p.Name,
            Description = p.Description,
            CategoryId  = p.CategoryId,
            Categories  = cats.Succeeded
                ? cats.Value!.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList()
                : new List<CategoryOption>()
        };
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromForm] ProjectEditViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _mediator.Send(new UpdateProjectCommand(vm.Id, vm.Name, vm.Description, vm.CategoryId));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Project updated" });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteProjectCommand(id));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Project deleted" });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var p = await _mediator.Send(new GetProjectQuery(id));
        if (p is null) return NotFound();
        var intResult = await _mediator.Send(new GetProjectIntegrationsQuery(id));
        var integrations = intResult.Succeeded ? intResult.Value! : Array.Empty<Application.Projects.Dtos.ProjectIntegrationDto>().AsReadOnly();
        var vm = new ProjectDetailsViewModel
        {
            Id           = p.Id,
            Name         = p.Name,
            Description  = p.Description,
            Integrations = integrations.Select(i => new IntegrationViewModel
            {
                Id                = i.Id,
                IntegrationType   = i.IntegrationType,
                ConfigurationJson = i.ConfigurationJson
            }).ToList()
        };
        return View(vm);
    }

    // ── Category management ────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var cats = await _mediator.Send(new GetCategoriesQuery());
        return View(cats.Succeeded ? cats.Value : Array.Empty<Application.Projects.Dtos.CategoryDto>().AsReadOnly());
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromForm] CategoryCreateViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _mediator.Send(new CreateCategoryCommand(vm.Name, vm.Description));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });
        return Ok(new { success = true, message = "Category created" });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var result = await _mediator.Send(new DeleteCategoryCommand(id));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Category deleted" });
    }
}
