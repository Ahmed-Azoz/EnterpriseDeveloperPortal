using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.DeleteRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Manages roles and project permissions.
/// All actions require the "Admin" role — permission management is an administrative surface.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public class PermissionsController : Controller
{
    private readonly IMediator _mediator;
    private readonly ILogger<PermissionsController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public PermissionsController(IMediator mediator, ILogger<PermissionsController> logger)
    {
        _mediator = mediator;
        _logger   = logger;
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
        if (id == default)
        {
            // New role — return an empty model.
            return PartialView("_RoleEdit", new Role());
        }

        var dto = await _mediator.Send(new GetRoleByIdQuery(id));
        if (dto is null) return NotFound();
        // Map DTO → domain entity to match the existing _RoleEdit partial view's @model.
        var role = new Role { Id = dto.Id, Name = dto.Name, Description = dto.Description };
        return PartialView("_RoleEdit", role);
    }

    /// <summary>
    /// Creates or updates a role. Accepts JSON body; the global adminFetch() helper sends
    /// the X-XSRF-TOKEN header on every call so the global AutoValidateAntiforgeryTokenAttribute
    /// is satisfied. All requests must carry a valid Admin JWT (enforced at class level).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RoleSave([FromBody] RoleSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "Role name is required." });

        if (request.Id == default)
        {
            var createResult = await _mediator.Send(new CreateRoleCommand(request.Name, request.Description));
            if (!createResult.Succeeded)
                return BadRequest(new { error = string.Join("; ", createResult.Errors) });
        }
        else
        {
            var updateResult = await _mediator.Send(new UpdateRoleCommand(request.Id, request.Name, request.Description));
            if (!updateResult.Succeeded)
                return BadRequest(new { error = string.Join("; ", updateResult.Errors) });
        }
        return Ok(new { success = true });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        if (id == default) return BadRequest(new { error = "Role id is required." });

        var result = await _mediator.Send(new DeleteRoleCommand(id));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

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

/// <summary>Request body for <c>POST /Permissions/RoleSave</c>.</summary>
public sealed record RoleSaveRequest(Guid Id, string Name, string? Description);
