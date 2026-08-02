using Microsoft.EntityFrameworkCore;
using PersistenceRole = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.RoleEntity;
using DomainRole = EnterpriseDeveloperPortal.Domain.Entities.Role;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class RoleRepository : GenericRepository<PersistenceRole, Guid>, Application.Permissions.Interfaces.IRoleRepository
{
    public RoleRepository(ApplicationDbContext context) : base(context) { }

    private static DomainRole MapToDomain(PersistenceRole r)
        => new DomainRole { Id = r.Id, Name = r.Name, Description = r.Description };

    private static PersistenceRole MapToPersistence(DomainRole d)
        => new PersistenceRole { Id = d.Id == default ? Guid.NewGuid() : d.Id, Name = d.Name, Description = d.Description };

    /// <summary>
    /// Tracked lookup — for use by command (write) handlers.
    /// </summary>
    public async Task<DomainRole?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await base.GetByIdAsync(id, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    /// <summary>
    /// Untracked lookup — for use by read-only query handlers.
    /// </summary>
    public async Task<DomainRole?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await FindByIdReadOnlyAsync(id, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    public async Task<IReadOnlyList<DomainRole>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddAsync(DomainRole role, CancellationToken cancellationToken = default)
    {
        var p = MapToPersistence(role);
        await base.AddAsync(p, cancellationToken);
    }

    public async Task UpdateAsync(DomainRole role, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { role.Id }, cancellationToken);
        if (existing == null) return;
        existing.Name = role.Name;
        existing.Description = role.Description;
        base.Update(existing);
    }

    public async Task RemoveAsync(DomainRole role, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { role.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }
}
