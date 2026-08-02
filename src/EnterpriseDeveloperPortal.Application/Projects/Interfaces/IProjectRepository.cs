using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

/// <summary>
/// Repository contract for <see cref="Project"/> persistence operations.
/// Uses domain entity types to decouple the Application layer from Infrastructure persistence classes.
/// </summary>
public interface IProjectRepository
{
    /// <summary>
    /// Retrieves a <b>tracked</b> <see cref="Project"/> by its ID.
    /// Use this in command handlers that will subsequently call <c>UpdateDomainAsync</c> or <c>RemoveDomainAsync</c>.
    /// </summary>
    Task<Project?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <b>untracked</b> <see cref="Project"/> by its ID.
    /// Use this in query handlers where the entity will not be modified.
    /// </summary>
    Task<Project?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted projects as an unordered list.</summary>
    Task<IReadOnlyList<Project>> GetAllDomainAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new project for insertion.</summary>
    Task AddDomainAsync(Project entity, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing project.</summary>
    Task UpdateDomainAsync(Project entity, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing project.</summary>
    Task RemoveDomainAsync(Project entity, CancellationToken cancellationToken = default);
}
