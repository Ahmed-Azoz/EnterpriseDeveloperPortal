using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface IProjectIntegrationRepository
{
    Task<ProjectIntegration?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectIntegration>> GetAllDomainAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all integrations that belong to the specified project.
    /// The filter is applied server-side; only matching rows are transferred from the database.
    /// </summary>
    Task<IReadOnlyList<ProjectIntegration>> GetForProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task AddDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
}
