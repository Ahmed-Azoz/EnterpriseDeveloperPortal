namespace EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

/// <summary>
/// Repository contract for managing <c>cfg.RolePermissions</c> join-table rows,
/// linking a <see cref="EnterpriseDeveloperPortal.Domain.Entities.Role"/> to a
/// <see cref="EnterpriseDeveloperPortal.Domain.Entities.Permission"/>.
/// </summary>
public interface IRolePermissionRepository
{
    /// <summary>Returns whether the given role already has the given permission assigned.</summary>
    Task<bool> ExistsAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new role-permission link for insertion.</summary>
    Task AssignAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Removes an existing role-permission link, if present.</summary>
    Task RemoveAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Returns all permission IDs currently assigned to the given role.</summary>
    Task<IReadOnlyList<Guid>> GetPermissionIdsForRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
}
