using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class PermissionRepository : GenericRepository<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionEntity, Guid>, Application.Permissions.Interfaces.IPermissionRepository
{
    public PermissionRepository(ApplicationDbContext context) : base(context) { }

    private static EnterpriseDeveloperPortal.Domain.Entities.Permission MapToDomain(EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionEntity e)
        => new EnterpriseDeveloperPortal.Domain.Entities.Permission { Id = e.Id, ProjectId = e.ProjectId, ResourceType = e.ResourceType, ResourceIdentifier = e.ResourceIdentifier, Action = e.Action, Description = e.Description };

    private static EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionEntity MapToPersistence(EnterpriseDeveloperPortal.Domain.Entities.Permission d)
        => new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionEntity { Id = d.Id == default ? Guid.NewGuid() : d.Id, ProjectId = d.ProjectId, ResourceType = d.ResourceType, ResourceIdentifier = d.ResourceIdentifier, Action = d.Action, Description = d.Description };

    /// <summary>Read-only point-lookup; uses <c>AsNoTracking</c> for query efficiency.</summary>
    public async Task<EnterpriseDeveloperPortal.Domain.Entities.Permission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await _dbSet.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    public async Task<IReadOnlyList<EnterpriseDeveloperPortal.Domain.Entities.Permission>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddAsync(EnterpriseDeveloperPortal.Domain.Entities.Permission permission, CancellationToken cancellationToken = default)
    {
        var p = MapToPersistence(permission);
        await base.AddAsync(p, cancellationToken);
    }

    public async Task UpdateAsync(EnterpriseDeveloperPortal.Domain.Entities.Permission permission, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { permission.Id }, cancellationToken);
        if (existing == null) return;
        existing.ProjectId = permission.ProjectId;
        existing.ResourceType = permission.ResourceType;
        existing.ResourceIdentifier = permission.ResourceIdentifier;
        existing.Action = permission.Action;
        existing.Description = permission.Description;
        base.Update(existing);
    }

    public async Task RemoveAsync(EnterpriseDeveloperPortal.Domain.Entities.Permission permission, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { permission.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }

    public async Task<IReadOnlyList<EnterpriseDeveloperPortal.Domain.Entities.Permission>> GetForProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var list = await _dbSet.Where(p => p.ProjectId == projectId).AsNoTracking().ToListAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }
}
