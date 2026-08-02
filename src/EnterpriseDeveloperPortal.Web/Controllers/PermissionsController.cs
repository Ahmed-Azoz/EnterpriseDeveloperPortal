using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Web.Controllers;

[Authorize]
public class PermissionsController : Controller
{
    private readonly IMediator _mediator;

    public PermissionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        ViewBag.Projects = projects;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Roles()
    {
        var roles = await _mediator.Send(new GetAllRolesQuery());
        // Map DTOs → domain entities to match the existing Roles view's @model.
        var domainRoles = roles.Select(r => new Role { Id = r.Id, Name = r.Name, Description = r.Description })
                               .ToList();
        return View(domainRoles);
    }

    [HttpGet]
    public async Task<IActionResult> RoleEdit(Guid id)
    {
        var dto = await _mediator.Send(new GetRoleByIdQuery(id));
        if (dto is null) return NotFound();
        // Map DTO → domain entity to match the existing _RoleEdit partial view's @model.
        var role = new Role { Id = dto.Id, Name = dto.Name, Description = dto.Description };
        return PartialView("_RoleEdit", role);
    }

    [HttpPost]
    public async Task<IActionResult> RoleSave([FromForm] Role role)
    {
        if (role.Id == default)
        {
            var createResult = await _mediator.Send(new CreateRoleCommand(role.Name, role.Description));
            if (!createResult.Succeeded) return BadRequest(createResult);
        }
        else
        {
            var updateResult = await _mediator.Send(new UpdateRoleCommand(role.Id, role.Name, role.Description));
            if (!updateResult.Succeeded) return BadRequest(updateResult);
        }
        return Ok(new { success = true });
    }

    [HttpGet]
    public async Task<IActionResult> ProjectPermissions(Guid projectId)
    {
        var perms = await _mediator.Send(new GetProjectPermissionsQuery(projectId));
        // Returning DTOs directly — JSON field names are identical to domain entity properties.
        return Json(perms);
    }
}
