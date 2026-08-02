using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface IProjectRepository
{
    Task<Project?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Project>> GetAllDomainAsync(CancellationToken cancellationToken = default);
    Task AddDomainAsync(Project entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(Project entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(Project entity, CancellationToken cancellationToken = default);
}
