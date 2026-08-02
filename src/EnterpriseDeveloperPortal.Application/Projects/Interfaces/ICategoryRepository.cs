using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface ICategoryRepository
{
    /// <summary>Tracked lookup for command (write) paths; benefits from EF identity-map caching.</summary>
    Task<Category?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Untracked lookup for read-only query paths; avoids change-tracker overhead.</summary>
    Task<Category?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetAllDomainAsync(CancellationToken cancellationToken = default);
    Task AddDomainAsync(Category entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(Category entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(Category entity, CancellationToken cancellationToken = default);
}
