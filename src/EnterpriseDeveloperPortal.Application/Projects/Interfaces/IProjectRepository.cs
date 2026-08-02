using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface IProjectRepository
{
    /// <summary>Tracked lookup for command (write) paths; benefits from EF identity-map caching.</summary>
    Task<Project?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Untracked lookup for read-only query paths; avoids change-tracker overhead.</summary>
    Task<Project?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> GetAllDomainAsync(CancellationToken cancellationToken = default);
    Task AddDomainAsync(Project entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(Project entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(Project entity, CancellationToken cancellationToken = default);
}
