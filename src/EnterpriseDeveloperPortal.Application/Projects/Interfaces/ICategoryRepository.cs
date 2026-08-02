using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Interfaces;

public interface ICategoryRepository
{
    Task<Category?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetAllDomainAsync(CancellationToken cancellationToken = default);
    Task AddDomainAsync(Category entity, CancellationToken cancellationToken = default);
    Task UpdateDomainAsync(Category entity, CancellationToken cancellationToken = default);
    Task RemoveDomainAsync(Category entity, CancellationToken cancellationToken = default);
}
