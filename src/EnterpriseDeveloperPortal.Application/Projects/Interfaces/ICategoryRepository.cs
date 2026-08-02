using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

/// <summary>
/// Repository contract for <see cref="Category"/> persistence operations.
/// Uses domain entity types to decouple the Application layer from Infrastructure persistence classes.
/// </summary>
public interface ICategoryRepository
{
    /// <summary>
    /// Retrieves a <b>tracked</b> <see cref="Category"/> by its ID.
    /// Use this in command handlers that will subsequently call <c>UpdateDomainAsync</c> or <c>RemoveDomainAsync</c>.
    /// </summary>
    Task<Category?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <b>untracked</b> <see cref="Category"/> by its ID.
    /// Use this in query handlers where the entity will not be modified.
    /// </summary>
    Task<Category?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted categories as an unordered list.</summary>
    Task<IReadOnlyList<Category>> GetAllDomainAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new category for insertion.</summary>
    Task AddDomainAsync(Category entity, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing category.</summary>
    Task UpdateDomainAsync(Category entity, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing category.</summary>
    Task RemoveDomainAsync(Category entity, CancellationToken cancellationToken = default);
}
