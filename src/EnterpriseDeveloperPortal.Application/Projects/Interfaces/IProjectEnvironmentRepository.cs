using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

/// <summary>
/// Repository contract for <see cref="ProjectEnvironment"/> and its 1-to-1 sub-entities
/// (database connection, API configuration, feature flags).
/// </summary>
public interface IProjectEnvironmentRepository
{
    /// <summary>Returns all environments for a project, including sub-entities, untracked.</summary>
    Task<IReadOnlyList<ProjectEnvironment>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Returns a single environment with sub-entities, untracked. Returns <see langword="null"/> if not found.</summary>
    Task<ProjectEnvironment?> GetByIdAsync(Guid environmentId, CancellationToken cancellationToken = default);

    /// <summary>Stages both <see cref="ProjectEnvironment"/> records (Production + Pre-Production) for a new project.</summary>
    Task AddRangeAsync(IEnumerable<ProjectEnvironment> environments, CancellationToken cancellationToken = default);

    /// <summary>Upserts the database-connection row for an environment.</summary>
    Task SaveDatabaseConnectionAsync(ProjectDatabaseConnection connection, CancellationToken cancellationToken = default);

    /// <summary>Upserts the API-configuration row for an environment.</summary>
    Task SaveApiConfigurationAsync(ProjectApiConfiguration config, CancellationToken cancellationToken = default);

    /// <summary>Upserts the feature-flags row for an environment.</summary>
    Task SaveFeaturesAsync(ProjectFeature features, CancellationToken cancellationToken = default);
}
