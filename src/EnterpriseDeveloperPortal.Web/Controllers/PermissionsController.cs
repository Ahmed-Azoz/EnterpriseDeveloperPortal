using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.DeleteRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.CreatePermission;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdatePermission;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.DeletePermission;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromRole;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToUser;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromUser;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignRoleToUser;
using EnterpriseDeveloperPortal.Application.Permissions.Commands.RemoveRoleFromUser;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;
using EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRolePermissionIds;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Manages roles and project permissions.
/// All actions require the "Admin" role — permission management is an administrative surface.
/// Accepts both the browser session Cookie (for page navigation after interactive login) and a
/// Bearer JWT (for Ajax/API-style calls made by adminFetch() and automated/API clients), so
/// that a valid Admin JWT alone is sufficient without also holding a session cookie.
/// </summary>
[Authorize(Policy = "AdminOnly", AuthenticationSchemes =
    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
    JwtBearerDefaults.AuthenticationScheme)]
public class PermissionsController : Controller
{
    private readonly IMediator _mediator;
    private readonly IUserLookupService _users;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<PermissionsController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public PermissionsController(
        IMediator mediator,
        IUserLookupService users,
        ApplicationDbContext db,
        ILogger<PermissionsController> logger)
    {
        _mediator = mediator;
        _users    = users;
        _db       = db;
        _logger   = logger;
    }

    /// <summary>Returns all Identity users for the direct-permission User dropdown.</summary>
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken ct)
    {
        var users = await _users.GetAllAsync(ct);
        return Json(users.Select(u => new
        {
            id       = u.Id,
            userName = u.UserName,
            email    = u.Email,
            display  = !string.IsNullOrWhiteSpace(u.UserName) ? u.UserName : u.Email,
        }));
    }

    /// <summary>
    /// Returns the tables discovered for the given project (via the existing resource-discovery
    /// mechanism, <c>cfg.Resources</c>), for use in the Table dropdown of the permission form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProjectTables(Guid projectId, CancellationToken ct)
    {
        if (projectId == default)
            return BadRequest(new { error = "projectId is required." });

        var tables = await _db.Resources
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId
                     && r.ResourceType == (int)ResourceType.Table
                     && r.IsActive)
            .OrderBy(r => r.ResourceName)
            .Select(r => new { r.Id, r.ResourceName })
            .Distinct()
            .ToListAsync(ct);

        return Json(tables);
    }

    /// <summary>
    /// Returns the resources discovered for the given project and resource type ("Table" or
    /// "API"), for use in the resource dropdown of the permission form. Defaults to "Table" for
    /// backward compatibility with existing callers.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProjectResources(Guid projectId, string? resourceType, Guid? environmentId, CancellationToken ct)
    {
        if (projectId == default)
            return BadRequest(new { error = "projectId is required." });

        var typeFilter = string.Equals(resourceType, "API", StringComparison.OrdinalIgnoreCase)
            ? ResourceType.API
            : ResourceType.Table;

        // EnvironmentId scopes the dropdown to a single environment so that same-named resources
        // across environments (e.g. "Customers" in both Development and Production) are never
        // collapsed together — each row keeps its own Resource.Id, which is what
        // AuthorizationEngine uses to scope a permission to a specific environment.
        var query = _db.Resources
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId
                     && r.ResourceType == (int)typeFilter
                     && r.IsActive);

        if (environmentId.HasValue)
            query = query.Where(r => r.EnvironmentId == environmentId.Value);

        var resources = await query
            .OrderBy(r => r.ResourceName)
            .Select(r => new { r.Id, r.ResourceName, r.EnvironmentId })
            .ToListAsync(ct);

        return Json(resources);
    }

    /// <summary>
    /// Returns the environments (Production / Pre-Production) belonging to the given project, for
    /// use in the Direct Permission modal's Environment dropdown.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProjectEnvironments(Guid projectId, CancellationToken ct)
    {
        if (projectId == default)
            return BadRequest(new { error = "projectId is required." });

        var envs = await _db.ProjectEnvironments
            .AsNoTracking()
            .Where(e => e.ProjectId == projectId)
            .OrderBy(e => e.Name)
            .Select(e => new { e.Id, e.Name })
            .ToListAsync(ct);

        return Json(envs);
    }

    /// <summary>
    /// Returns roles scoped to the given project, for use in cascading Role dropdowns
    /// (e.g. the User-Role assignment screen). Only roles whose ProjectId exactly matches
    /// are returned — defends against a manipulated request selecting a role from another project.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRolesForProject(Guid projectId, CancellationToken ct)
    {
        if (projectId == default)
            return BadRequest(new { error = "projectId is required." });

        var roles = await _db.Roles
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct);

        return Json(roles);
    }

    /// <summary>
    /// Returns the flattened, user-centric permissions grid: every direct user permission grant
    /// (Role = "Direct") and every role-permission assignment expanded per assigned user
    /// (Role = actual role name). Resolves display names for User/Project/Role server-side so the
    /// browser never needs to guess relationships.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPermissionsGrid(CancellationToken ct)
    {
        var users = await _users.GetAllAsync(ct);
        var userLookup = users.ToDictionary(u => u.Id, u => !string.IsNullOrWhiteSpace(u.UserName) ? u.UserName! : (u.Email ?? u.Id.ToString()));

        var projects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var projectLookup = projects.ToDictionary(p => p.Id, p => p.Name);

        var permissions = await _db.Permissions
            .AsNoTracking()
            .ToListAsync(ct);

        var rolePermissionLinks = await _db.RolePermissions.AsNoTracking().ToListAsync(ct);
        var roles = await _db.Roles.AsNoTracking().ToListAsync(ct);
        var roleLookup = roles.ToDictionary(r => r.Id, r => r);
        var userRoles = await _db.UserRoles.AsNoTracking().ToListAsync(ct);

        var rows = new List<object>();

        foreach (var perm in permissions)
        {
            if (perm.SubjectUserId.HasValue)
            {
                // Direct user permission — one row, Role = "Direct".
                rows.Add(new
                {
                    id = perm.Id,
                    kind = "Direct",
                    userId = perm.SubjectUserId,
                    userName = userLookup.TryGetValue(perm.SubjectUserId.Value, out var uName) ? uName : perm.SubjectUserId.Value.ToString(),
                    projectId = perm.ProjectId,
                    projectName = perm.ProjectId.HasValue && projectLookup.TryGetValue(perm.ProjectId.Value, out var pName) ? pName : null,
                    roleId = (Guid?)null,
                    roleName = "Direct",
                    resourceType = perm.ResourceType,
                    resourceIdentifier = perm.ResourceIdentifier,
                    action = perm.Action,
                    effect = perm.Effect,
                    description = perm.Description,
                    createdAt = perm.CreationTime
                });
            }
            else
            {
                // Role-assignable permission — expand to one row per user holding a role that has it linked.
                var linkedRoleIds = rolePermissionLinks.Where(l => l.PermissionId == perm.Id).Select(l => l.RoleId).ToList();
                foreach (var roleId in linkedRoleIds)
                {
                    if (!roleLookup.TryGetValue(roleId, out var role)) continue;

                    var assignedUserIds = userRoles.Where(ur => ur.RoleId == roleId).Select(ur => ur.UserId).ToList();
                    foreach (var userId in assignedUserIds)
                    {
                        rows.Add(new
                        {
                            id = perm.Id,
                            kind = "Role",
                            userId = userId,
                            userName = userLookup.TryGetValue(userId, out var uName2) ? uName2 : userId.ToString(),
                            projectId = perm.ProjectId,
                            projectName = perm.ProjectId.HasValue && projectLookup.TryGetValue(perm.ProjectId.Value, out var pName2) ? pName2 : null,
                            roleId = role.Id,
                            roleName = role.Name,
                            resourceType = perm.ResourceType,
                            resourceIdentifier = perm.ResourceIdentifier,
                            action = perm.Action,
                            effect = perm.Effect,
                            description = perm.Description,
                            createdAt = perm.CreationTime
                        });
                    }
                }
            }
        }

        return Json(rows);
    }

    /// <summary>Returns all project-scoped User+Role assignments (for the User Role Assignment admin screen).</summary>
    [HttpGet]
    public async Task<IActionResult> GetUserRoleAssignments(CancellationToken ct)
    {
        var users = await _users.GetAllAsync(ct);
        var userLookup = users.ToDictionary(u => u.Id, u => !string.IsNullOrWhiteSpace(u.UserName) ? u.UserName! : (u.Email ?? u.Id.ToString()));

        var projects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var projectLookup = projects.ToDictionary(p => p.Id, p => p.Name);

        var roles = await _db.Roles.AsNoTracking().ToListAsync(ct);
        var roleLookup = roles.ToDictionary(r => r.Id, r => r);

        var assignments = await _db.UserRoles.AsNoTracking().ToListAsync(ct);

        var rows = assignments
            .Where(a => roleLookup.ContainsKey(a.RoleId))
            .Select(a =>
            {
                var role = roleLookup[a.RoleId];
                return new
                {
                    id = a.Id,
                    userId = a.UserId,
                    userName = userLookup.TryGetValue(a.UserId, out var uName) ? uName : a.UserId.ToString(),
                    roleId = role.Id,
                    roleName = role.Name,
                    projectId = role.ProjectId,
                    projectName = role.ProjectId.HasValue && projectLookup.TryGetValue(role.ProjectId.Value, out var pName) ? pName : null
                };
            })
            .ToList();

        return Json(rows);
    }

    /// <summary>Assigns a project-scoped role to a user (idempotent). Server validates user/role existence.</summary>
    [HttpPost]
    public async Task<IActionResult> AssignUserRole([FromBody] UserRoleRequest request)
    {
        if (request.UserId == default || request.RoleId == default)
            return BadRequest(new { error = "UserId and RoleId are required." });

        var result = await _mediator.Send(new AssignRoleToUserCommand(request.UserId, request.RoleId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }

    /// <summary>Removes a project-scoped role assignment from a user.</summary>
    [HttpPost]
    public async Task<IActionResult> RemoveUserRole([FromBody] UserRoleRequest request)
    {
        if (request.UserId == default || request.RoleId == default)
            return BadRequest(new { error = "UserId and RoleId are required." });

        var result = await _mediator.Send(new RemoveRoleFromUserCommand(request.UserId, request.RoleId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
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
        return PartialView("Roles", domainRoles);
    }

    /// <summary>
    /// Returns all roles with resolved Project name, assigned-user count, and permission count,
    /// for the Role Management grid (Priority 9.4).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRolesDetailed(CancellationToken ct)
    {
        var roles = await _db.Roles.AsNoTracking().ToListAsync(ct);
        var projects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var projectLookup = projects.ToDictionary(p => p.Id, p => p.Name);

        var userRoleCounts = await _db.UserRoles.AsNoTracking()
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var userCountLookup = userRoleCounts.ToDictionary(x => x.RoleId, x => x.Count);

        var rolePermissionCounts = await _db.RolePermissions.AsNoTracking()
            .GroupBy(rp => rp.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var permCountLookup = rolePermissionCounts.ToDictionary(x => x.RoleId, x => x.Count);

        var rows = roles
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                id = r.Id,
                name = r.Name,
                description = r.Description,
                projectId = r.ProjectId,
                projectName = r.ProjectId.HasValue && projectLookup.TryGetValue(r.ProjectId.Value, out var pName) ? pName : null,
                assignedUsersCount = userCountLookup.TryGetValue(r.Id, out var uc) ? uc : 0,
                permissionsCount = permCountLookup.TryGetValue(r.Id, out var pc) ? pc : 0,
                createdAt = r.CreationTime
            })
            .ToList();

        return Json(rows);
    }

    [HttpGet]
    public async Task<IActionResult> RoleEdit(Guid id)
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        ViewBag.Projects = projects;

        if (id == default)
        {
            // New role — return an empty model.
            return PartialView("_RoleEdit", new Role());
        }

        var dto = await _mediator.Send(new GetRoleByIdQuery(id));
        if (dto is null) return NotFound();
        // Map DTO → domain entity to match the existing _RoleEdit partial view's @model.
        var role = new Role { Id = dto.Id, Name = dto.Name, Description = dto.Description, ProjectId = dto.ProjectId };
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
            var createResult = await _mediator.Send(new CreateRoleCommand(request.ProjectId, request.Name, request.Description));
            if (!createResult.Succeeded)
                return BadRequest(new { error = string.Join("; ", createResult.Errors) });
        }
        else
        {
            var updateResult = await _mediator.Send(new UpdateRoleCommand(request.Id, request.ProjectId, request.Name, request.Description));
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

    /// <summary>Returns the IDs of all permissions currently assigned to the given role, for checkbox state.</summary>
    [HttpGet]
    public async Task<IActionResult> RolePermissionIds(Guid roleId)
    {
        var ids = await _mediator.Send(new GetRolePermissionIdsQuery(roleId));
        return Json(ids);
    }

    /// <summary>
    /// Creates or updates a fine-grained access-control permission. Accepts JSON body; the
    /// global adminFetch() helper sends the X-XSRF-TOKEN header on every call so the global
    /// AutoValidateAntiforgeryTokenAttribute is satisfied.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> PermissionSave([FromBody] PermissionSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResourceType) || string.IsNullOrWhiteSpace(request.ResourceIdentifier) || string.IsNullOrWhiteSpace(request.Action))
            return BadRequest(new { error = "ResourceType, ResourceIdentifier and Action are required." });

        // Server-side validation:
        // Table and API resources support different actions.
        var resourceType = request.ResourceType.Trim().ToUpperInvariant();
        var action = request.Action.Trim().ToUpperInvariant();

        var validActions = resourceType switch
        {
            "TABLE" => new[]
            {
            "SELECT",
            "UPDATE",
            "DELETE"
        },

            "API" => new[]
            {
            "GET",
            "POST",
            "PUT",
            "PATCH",
            "DELETE",
            "OPTIONS",
            "HEAD"
        },

            _ => Array.Empty<string>()
        };

        if (!validActions.Contains(action))
        {
            return BadRequest(new
            {
                error = $"Action '{request.Action}' is not valid for resource type '{request.ResourceType}'."
            });
        }

        if (request.SubjectUserId.HasValue && !request.ProjectId.HasValue)
            return BadRequest(new
            {
                error = "ProjectId is required for a direct user permission."
            });

        // Server-side validation: never trust the browser.
        // If this is a direct user grant against a Table or API resource,
        // verify the resource actually belongs to the selected project.
        if (request.SubjectUserId.HasValue &&
            request.ProjectId.HasValue &&
            (string.Equals(
                request.ResourceType,
                nameof(ResourceType.Table),
                StringComparison.OrdinalIgnoreCase) ||
             string.Equals(
                request.ResourceType,
                nameof(ResourceType.API),
                StringComparison.OrdinalIgnoreCase)))
        {
            var expectedType =
                string.Equals(
                    request.ResourceType,
                    nameof(ResourceType.API),
                    StringComparison.OrdinalIgnoreCase)
                    ? ResourceType.API
                    : ResourceType.Table;

            var belongsToProject = await _db.Resources
                .AsNoTracking()
                .AnyAsync(r =>
                    r.ProjectId == request.ProjectId.Value &&
                    r.ResourceType == (int)expectedType &&
                    r.ResourceName == request.ResourceIdentifier &&
                    r.IsActive);

            if (!belongsToProject)
            {
                return BadRequest(new
                {
                    error = "The selected resource does not belong to the selected project."
                });
            }
        }

        if (request.Id == default)
        {
            var createResult = await _mediator.Send(new CreatePermissionCommand(
                request.ProjectId, request.ResourceType, request.ResourceIdentifier, request.Action,
                request.Description, request.ResourceId, request.Effect, request.Priority, request.SubjectUserId));
            if (!createResult.Succeeded)
                return BadRequest(new { error = string.Join("; ", createResult.Errors) });

            return Ok(new { success = true, permission = createResult.Value });
        }
        else
        {
            var updateResult = await _mediator.Send(new UpdatePermissionCommand(
                request.Id, request.ProjectId, request.ResourceType, request.ResourceIdentifier, request.Action,
                request.Description, request.ResourceId, request.Effect, request.Priority, request.SubjectUserId));
            if (!updateResult.Succeeded)
                return BadRequest(new { error = string.Join("; ", updateResult.Errors) });

            return Ok(new { success = true });
        }
    }

    /// <summary>Soft-deletes an existing permission.</summary>
    [HttpPost]
    public async Task<IActionResult> DeletePermission(Guid id)
    {
        if (id == default) return BadRequest(new { error = "Permission id is required." });

        var result = await _mediator.Send(new DeletePermissionCommand(id));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }

    /// <summary>Grants a permission to a role.</summary>
    [HttpPost]
    public async Task<IActionResult> AssignPermissionToRole([FromBody] RolePermissionRequest request)
    {
        if (request.RoleId == default || request.PermissionId == default)
            return BadRequest(new { error = "RoleId and PermissionId are required." });

        var result = await _mediator.Send(new AssignPermissionToRoleCommand(request.RoleId, request.PermissionId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }

    /// <summary>Revokes a permission from a role.</summary>
    [HttpPost]
    public async Task<IActionResult> RemovePermissionFromRole([FromBody] RolePermissionRequest request)
    {
        if (request.RoleId == default || request.PermissionId == default)
            return BadRequest(new { error = "RoleId and PermissionId are required." });

        var result = await _mediator.Send(new RemovePermissionFromRoleCommand(request.RoleId, request.PermissionId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }

    /// <summary>Directly grants a permission to a user, bypassing role membership.</summary>
    [HttpPost]
    public async Task<IActionResult> AssignPermissionToUser([FromBody] UserPermissionRequest request)
    {
        if (request.SubjectUserId == default || request.PermissionId == default)
            return BadRequest(new { error = "SubjectUserId and PermissionId are required." });

        var result = await _mediator.Send(new AssignPermissionToUserCommand(request.SubjectUserId, request.PermissionId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }

    /// <summary>Revokes a direct user-permission grant.</summary>
    [HttpPost]
    public async Task<IActionResult> RemovePermissionFromUser([FromBody] UserPermissionRequest request)
    {
        if (request.SubjectUserId == default || request.PermissionId == default)
            return BadRequest(new { error = "SubjectUserId and PermissionId are required." });

        var result = await _mediator.Send(new RemovePermissionFromUserCommand(request.SubjectUserId, request.PermissionId));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        return Ok(new { success = true });
    }
}

/// <summary>Request body for <c>POST /Permissions/RoleSave</c>.</summary>
public sealed record RoleSaveRequest(Guid Id, Guid? ProjectId, string Name, string? Description);

/// <summary>Request body for <c>POST /Permissions/PermissionSave</c>.</summary>
public sealed record PermissionSaveRequest(
    Guid Id,
    Guid? ProjectId,
    string ResourceType,
    string ResourceIdentifier,
    string Action,
    string? Description,
    Guid? ResourceId = null,
    PermissionEffect Effect = PermissionEffect.Allow,
    int Priority = 0,
    Guid? SubjectUserId = null);

/// <summary>Request body for <c>POST /Permissions/AssignPermissionToRole</c> and <c>RemovePermissionFromRole</c>.</summary>
public sealed record RolePermissionRequest(Guid RoleId, Guid PermissionId);

/// <summary>Request body for <c>POST /Permissions/AssignPermissionToUser</c> and <c>RemovePermissionFromUser</c>.</summary>
public sealed record UserPermissionRequest(Guid SubjectUserId, Guid PermissionId);

/// <summary>Request body for <c>POST /Permissions/AssignUserRole</c> and <c>RemoveUserRole</c>.</summary>
public sealed record UserRoleRequest(Guid UserId, Guid RoleId);
