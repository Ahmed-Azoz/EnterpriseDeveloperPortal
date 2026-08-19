using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Authorization;

/// <summary>
/// Derives the set of projects a non-admin user can access from the existing permission
/// tables (<c>cfg.UserRoles</c>, <c>cfg.RolePermissions</c>, <c>cfg.PermissionAssignments</c>,
/// and direct <c>cfg.Permissions</c> grants), mirroring the candidate-gathering logic already
/// used by <see cref="AuthorizationEngine"/>. Used only for UI scoping (Dashboard/Projects),
/// never as an authorization decision itself.
/// </summary>
public sealed class AuthorizedProjectsService : IAuthorizedProjectsService
{
    private readonly ApplicationDbContext _db;

    public AuthorizedProjectsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<Guid>> GetAuthorizedProjectIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var projectIds = new HashSet<Guid>();

        // Project-scoped role membership (cfg.UserRoles -> cfg.Roles.ProjectId)
        var viaRoles = await _db.Set<UserRoleRecord>()
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role!.ProjectId)
            .Where(pid => pid.HasValue)
            .Select(pid => pid!.Value)
            .ToListAsync(cancellationToken);
        foreach (var pid in viaRoles) projectIds.Add(pid);

        // Direct permission assignments (cfg.PermissionAssignments -> cfg.Permissions.ProjectId)
        var viaAssignments = await _db.Set<PermissionAssignmentRecord>()
            .AsNoTracking()
            .Where(pa => pa.SubjectUserId == userId && !pa.IsDeleted)
            .Select(pa => pa.Permission!.ProjectId)
            .Where(pid => pid.HasValue)
            .Select(pid => pid!.Value)
            .ToListAsync(cancellationToken);
        foreach (var pid in viaAssignments) projectIds.Add(pid);

        // Direct user + project permissions (cfg.Permissions.SubjectUserId)
        var viaDirect = await _db.Set<PermissionRecord>()
            .AsNoTracking()
            .Where(p => p.SubjectUserId == userId)
            .Select(p => p.ProjectId)
            .Where(pid => pid.HasValue)
            .Select(pid => pid!.Value)
            .ToListAsync(cancellationToken);
        foreach (var pid in viaDirect) projectIds.Add(pid);

        return projectIds;
    }
}
