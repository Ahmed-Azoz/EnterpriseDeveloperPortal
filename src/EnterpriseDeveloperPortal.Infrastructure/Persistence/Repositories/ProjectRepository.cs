using Microsoft.EntityFrameworkCore;
using PersistenceProject = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Project;
using DomainProject = EnterpriseDeveloperPortal.Domain.Entities.Project;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class ProjectRepository : GenericRepository<PersistenceProject, Guid>, Application.Projects.Interfaces.IProjectRepository
{
    public ProjectRepository(ApplicationDbContext context) : base(context)
    {
    }

    public override async Task<IReadOnlyList<PersistenceProject>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Include(p => p.Category).AsNoTracking().ToListAsync(cancellationToken);
    }

    private static DomainProject MapToDomain(PersistenceProject entity)
        => new DomainProject { Id = entity.Id, Name = entity.Name, Description = entity.Description, CategoryId = entity.CategoryId };

    private static PersistenceProject MapToPersistence(DomainProject domain)
        => new PersistenceProject { Id = domain.Id == default ? Guid.NewGuid() : domain.Id, Name = domain.Name, Description = domain.Description, CategoryId = domain.CategoryId };

    /// <summary>
    /// Tracked lookup — for use by command (write) handlers.
    /// </summary>
    public async Task<DomainProject?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await base.GetByIdAsync(id, cancellationToken);
        if (entity == null) return null;
        return MapToDomain(entity);
    }

    /// <summary>
    /// Untracked lookup — for use by read-only query handlers.
    /// </summary>
    public async Task<DomainProject?> GetDomainByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await FindByIdReadOnlyAsync(id, cancellationToken);
        if (entity == null) return null;
        return MapToDomain(entity);
    }

    public async Task<IReadOnlyList<DomainProject>> GetAllDomainAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddDomainAsync(DomainProject domainEntity, CancellationToken cancellationToken = default)
    {
        var persistence = MapToPersistence(domainEntity);
        await base.AddAsync(persistence, cancellationToken);
    }

    public async Task UpdateDomainAsync(DomainProject domainEntity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { domainEntity.Id }, cancellationToken);
        if (existing == null) return;
        existing.Name = domainEntity.Name;
        existing.Description = domainEntity.Description;
        existing.CategoryId = domainEntity.CategoryId;
        base.Update(existing);
    }

    public async Task RemoveDomainAsync(DomainProject domainEntity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { domainEntity.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }
}
