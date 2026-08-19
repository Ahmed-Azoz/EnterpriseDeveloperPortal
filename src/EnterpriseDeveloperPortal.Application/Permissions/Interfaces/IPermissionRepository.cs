using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

/// <summary>
/// Repository contract for <see cref="Permission"/> persistence operations.
/// </summary>
public interface IPermissionRepository
{
    /// <summary>Retrieves a permission by its primary key, or <see langword="null"/> if not found.</summary>
    Task<Permission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted permissions as an unordered list.</summary>
    Task<IReadOnlyList<Permission>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new permission for insertion.</summary>
    Task AddAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing permission.</summary>
    Task UpdateAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing permission.</summary>
    Task RemoveAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all permissions scoped to the specified project.
    /// The filter is applied server-side.
    /// </summary>
    Task<IReadOnlyList<Permission>> GetForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns whether a direct user permission already exists for the given
    /// (SubjectUserId, ProjectId, ResourceType, ResourceIdentifier, Action) combination.
    /// When <paramref name="excludeId"/> is supplied, that permission's own row is excluded
    /// from the check (used when editing an existing permission).
    /// </summary>
    Task<bool> ExistsDuplicateAsync(
        Guid subjectUserId,
        Guid? projectId,
        string resourceType,
        string resourceIdentifier,
        string action,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);
}
