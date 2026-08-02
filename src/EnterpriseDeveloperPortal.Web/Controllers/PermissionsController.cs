using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class PermissionsController : Controller
{
    private readonly Application.Permissions.Interfaces.IRoleRepository _roleRepo;
    private readonly Application.Permissions.Interfaces.IPermissionRepository _permRepo;
    private readonly Application.Projects.Interfaces.IProjectRepository _projectRepo;

    public PermissionsController(Application.Permissions.Interfaces.IRoleRepository roleRepo,
        Application.Permissions.Interfaces.IPermissionRepository permRepo,
        Application.Projects.Interfaces.IProjectRepository projectRepo)
    {
        _roleRepo = roleRepo;
        _permRepo = permRepo;
        _projectRepo = projectRepo;
    }

    public async Task<IActionResult> Index()
    {
        // show main permissions hub
        var projects = await _projectRepo.GetAllDomainAsync();
        ViewBag.Projects = projects;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Roles()
    {
        var roles = await _roleRepo.GetAllAsync();
        return View(roles);
    }

    [HttpGet]
    public async Task<IActionResult> RoleEdit(Guid id)
    {
        var r = await _roleRepo.GetByIdAsync(id);
        if (r == null) return NotFound();
        return PartialView("_RoleEdit", r);
    }

    [HttpPost]
    public async Task<IActionResult> RoleSave([FromForm] EnterpriseDeveloperPortal.Domain.Entities.Role role)
    {
        if(role.Id==default) { role.Id=Guid.NewGuid(); await _roleRepo.AddAsync(role); }
        else await _roleRepo.UpdateAsync(role);
        return Ok(new { success = true });
    }

    [HttpGet]
    public async Task<IActionResult> ProjectPermissions(Guid projectId)
    {
        var perms = await _permRepo.GetForProjectAsync(projectId);
        return Json(perms);
    }
}
