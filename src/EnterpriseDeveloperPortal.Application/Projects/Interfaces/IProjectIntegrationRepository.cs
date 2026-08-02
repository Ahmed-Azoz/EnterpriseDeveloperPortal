using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

/// <summary>
/// Repository contract for <see cref="ProjectIntegration"/> persistence operations.
/// Uses domain entity types to decouple the Application layer from Infrastructure persistence classes.
/// </summary>
public interface IProjectIntegrationRepository
{
    /// <summary>Retrieves a tracked <see cref="ProjectIntegration"/> by its ID, or <see langword="null"/> if not found.</summary>
    Task<ProjectIntegration?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted integrations across all projects as an unordered list.</summary>
    Task<IReadOnlyList<ProjectIntegration>> GetAllDomainAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all integrations that belong to the specified project.
    /// The filter is applied server-side; only matching rows are transferred from the database.
    /// </summary>
    /// <param name="projectId">The project whose integrations to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<ProjectIntegration>> GetForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new integration for insertion.</summary>
    Task AddDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing integration.</summary>
    Task UpdateDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing integration.</summary>
    Task RemoveDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
}
