using Microsoft.EntityFrameworkCore;
using System.Linq;
using PersistenceCategory = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category;
using DomainCategory = EnterpriseDeveloperPortal.Domain.Entities.Category;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class CategoryRepository : GenericRepository<PersistenceCategory, Guid>, Application.Projects.Interfaces.ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public override async Task<IReadOnlyList<PersistenceCategory>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    // Mapping helpers between persistence and domain entities
    private static DomainCategory MapToDomain(PersistenceCategory entity)
        => new DomainCategory { Id = entity.Id, Name = entity.Name, Description = entity.Description };

    private static PersistenceCategory MapToPersistence(DomainCategory domain)
        => new PersistenceCategory { Id = domain.Id == default ? Guid.NewGuid() : domain.Id, Name = domain.Name, Description = domain.Description };

    // Domain-aware methods (use domain-specific names to avoid signature collisions with base generic methods)
    /// <summary>
    /// Tracked lookup — for use by command (write) handlers.
    /// </summary>
    public async Task<DomainCategory?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await base.GetByIdAsync(id, cancellationToken);
        if (entity == null) return null;
        return MapToDomain(entity);
    }

    /// <summary>
    /// Untracked lookup — for use by read-only query handlers.
    /// </summary>
    public async Task<DomainCategory?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await FindByIdReadOnlyAsync(id, cancellationToken);
        if (entity == null) return null;
        return MapToDomain(entity);
    }

    public async Task<IReadOnlyList<DomainCategory>> GetAllDomainAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddDomainAsync(DomainCategory entity, CancellationToken cancellationToken = default)
    {
        var persistence = MapToPersistence(entity);
        await base.AddAsync(persistence, cancellationToken);
    }

    public async Task UpdateDomainAsync(DomainCategory entity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { entity.Id }, cancellationToken);
        if (existing == null) return;
        existing.Name = entity.Name;
        existing.Description = entity.Description;
        base.Update(existing);
    }

    public async Task RemoveDomainAsync(DomainCategory entity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { entity.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }
}
