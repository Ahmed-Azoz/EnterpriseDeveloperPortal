using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface IProjectIntegrationRepository
{
    Task<ProjectIntegration?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectIntegration>> GetAllDomainAsync(CancellationToken cancellationToken = default);
    Task AddDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(ProjectIntegration entity, CancellationToken cancellationToken = default);
}
