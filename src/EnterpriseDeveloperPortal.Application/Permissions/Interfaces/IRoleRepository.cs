using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

/// <summary>
/// Repository contract for <see cref="Role"/> persistence operations.
/// Provides both tracked (command path) and untracked (query path) lookup methods.
/// </summary>
public interface IRoleRepository
{
    /// <summary>
    /// Retrieves a <b>tracked</b> <see cref="Role"/> by its ID.
    /// Use this in command handlers that will subsequently call <c>UpdateAsync</c> or <c>RemoveAsync</c>.
    /// </summary>
    Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <b>untracked</b> <see cref="Role"/> by its ID.
    /// Use this in query handlers where the entity will not be modified.
    /// </summary>
    Task<Role?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted roles as an unordered list.</summary>
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new role for insertion.</summary>
    Task AddAsync(Role role, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing role.</summary>
    Task UpdateAsync(Role role, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing role.</summary>
    Task RemoveAsync(Role role, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns whether a non-deleted role with the given name already exists within the given
    /// project scope. Used to enforce "Role name must be unique within the same Project".
    /// </summary>
    Task<bool> ExistsDuplicateNameAsync(Guid? projectId, string name, Guid? excludeId, CancellationToken cancellationToken = default);
}
