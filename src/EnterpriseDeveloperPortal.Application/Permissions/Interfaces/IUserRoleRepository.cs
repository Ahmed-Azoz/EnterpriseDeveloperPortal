namespace EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

/// <summary>
/// Repository contract for managing <c>cfg.UserRoles</c> rows, linking an Identity user to a
/// project-scoped <see cref="EnterpriseDeveloperPortal.Domain.Entities.Role"/>.
/// </summary>
public interface IUserRoleRepository
{
    /// <summary>Returns whether the given user already has the given role assigned.</summary>
    Task<bool> ExistsAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new user-role link for insertion.</summary>
    Task AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    /// <summary>Removes an existing user-role link, if present.</summary>
    Task RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    /// <summary>Returns all role IDs currently assigned to the given user.</summary>
    Task<IReadOnlyList<Guid>> GetRoleIdsForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns all user IDs currently assigned to the given role.</summary>
    Task<IReadOnlyList<Guid>> GetUserIdsForRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
}
