using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class ProjectsController : Controller
{
    private readonly IProjectRepository _projectRepo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly IProjectIntegrationRepository _integrationRepo;

    public ProjectsController(IProjectRepository projectRepo, ICategoryRepository categoryRepo, IProjectIntegrationRepository integrationRepo)
    {
        _projectRepo = projectRepo;
        _categoryRepo = categoryRepo;
        _integrationRepo = integrationRepo;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _categoryRepo.GetAllDomainAsync();
        ViewBag.Categories = categories;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ListData()
    {
        var list = await _projectRepo.GetAllDomainAsync();
        var data = list.Select(p => new {
            id = p.Id,
            name = p.Name,
            category = p.CategoryId != Guid.Empty ? (await _categoryRepo.GetDomainByIdAsync(p.CategoryId))?.Name : "",
            description = p.Description
        });
        return Json(new { data });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new ProjectEditViewModel();
        var cats = await _categoryRepo.GetAllDomainAsync();
        vm.Categories = cats.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList();
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] ProjectEditViewModel vm)
    {
        if(!ModelState.IsValid) return BadRequest(ModelState);
        var project = new EnterpriseDeveloperPortal.Domain.Entities.Project { Id = Guid.NewGuid(), Name = vm.Name, Description = vm.Description, CategoryId = vm.CategoryId };
        await _projectRepo.AddDomainAsync(project);
        return Ok(new { success = true, message = "Project created" });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var p = await _projectRepo.GetDomainByIdAsync(id);
        if (p == null) return NotFound();
        var vm = new ProjectEditViewModel { Id = p.Id, Name = p.Name, Description = p.Description, CategoryId = p.CategoryId };
        var cats = await _categoryRepo.GetAllDomainAsync();
        vm.Categories = cats.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList();
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromForm] ProjectEditViewModel vm)
    {
        if(!ModelState.IsValid) return BadRequest(ModelState);
        var existing = await _projectRepo.GetDomainByIdAsync(vm.Id);
        if (existing == null) return NotFound();
        existing.Name = vm.Name;
        existing.Description = vm.Description;
        existing.CategoryId = vm.CategoryId;
        await _projectRepo.UpdateDomainAsync(existing);
        return Ok(new { success = true, message = "Project updated" });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var p = await _projectRepo.GetDomainByIdAsync(id);
        if (p == null) return NotFound();
        await _projectRepo.RemoveDomainAsync(p);
        return Ok(new { success = true, message = "Project deleted" });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var p = await _projectRepo.GetDomainByIdAsync(id);
        if (p == null) return NotFound();
        var integrations = await _integrationRepo.GetAllAsync(id);
        var vm = new ProjectDetailsViewModel { Id = p.Id, Name = p.Name, Description = p.Description, Integrations = integrations.Select(i => new IntegrationViewModel { Id = i.Id, IntegrationType = i.IntegrationType, ConfigurationJson = i.ConfigurationJson }).ToList() };
        return View(vm);
    }

    // Category management
    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var cats = await _categoryRepo.GetAllDomainAsync();
        return View(cats);
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromForm] CategoryCreateViewModel vm)
    {
        if(!ModelState.IsValid) return BadRequest(ModelState);
        var c = new EnterpriseDeveloperPortal.Domain.Entities.Category { Id = Guid.NewGuid(), Name = vm.Name, Description = vm.Description };
        await _categoryRepo.AddDomainAsync(c);
        return Ok(new { success = true, message = "Category created" });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var c = await _categoryRepo.GetDomainByIdAsync(id);
        if (c == null) return NotFound();
        await _categoryRepo.RemoveDomainAsync(c);
        return Ok(new { success = true, message = "Category deleted" });
    }
}
