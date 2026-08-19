namespace EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

/// <summary>
/// Repository contract for managing <c>cfg.PermissionAssignments</c> rows,
/// which directly grant a <see cref="EnterpriseDeveloperPortal.Domain.Entities.Permission"/>
/// to a specific Identity user, bypassing role membership.
/// </summary>
public interface IPermissionAssignmentRepository
{
    /// <summary>Returns whether the given user already has the given permission directly assigned.</summary>
    Task<bool> ExistsAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new direct user-permission grant for insertion.</summary>
    Task AssignAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Soft-removes an existing direct user-permission grant, if present.</summary>
    Task RemoveAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Returns all permission IDs currently directly assigned to the given user.</summary>
    Task<IReadOnlyList<Guid>> GetPermissionIdsForUserAsync(Guid subjectUserId, CancellationToken cancellationToken = default);
}
