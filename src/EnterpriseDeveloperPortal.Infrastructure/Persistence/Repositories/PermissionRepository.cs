using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class PermissionRepository : GenericRepository<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionRecord, Guid>, Application.Permissions.Interfaces.IPermissionRepository
{
    public PermissionRepository(ApplicationDbContext context) : base(context) { }

    private static EnterpriseDeveloperPortal.Domain.Entities.Permission MapToDomain(EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionRecord e)
        => new EnterpriseDeveloperPortal.Domain.Entities.Permission
        {
            Id = e.Id,
            SubjectUserId = e.SubjectUserId,
            ProjectId = e.ProjectId,
            ResourceId = e.ResourceId,
            ResourceType = e.ResourceType,
            ResourceIdentifier = e.ResourceIdentifier,
            Action = e.Action,
            Effect = (EnterpriseDeveloperPortal.Domain.Entities.PermissionEffect)e.Effect,
            Priority = e.Priority,
            Description = e.Description
        };

    private static EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionRecord MapToPersistence(EnterpriseDeveloperPortal.Domain.Entities.Permission d)
        => new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.PermissionRecord
        {
            Id = d.Id == default ? Guid.NewGuid() : d.Id,
            SubjectUserId = d.SubjectUserId,
            ProjectId = d.ProjectId,
            ResourceId = d.ResourceId,
            ResourceType = d.ResourceType,
            ResourceIdentifier = d.ResourceIdentifier,
            Action = d.Action,
            Effect = (int)d.Effect,
            Priority = d.Priority,
            Description = d.Description
        };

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
        existing.SubjectUserId = permission.SubjectUserId;
        existing.ProjectId = permission.ProjectId;
        existing.ResourceId = permission.ResourceId;
        existing.ResourceType = permission.ResourceType;
        existing.ResourceIdentifier = permission.ResourceIdentifier;
        existing.Action = permission.Action;
        existing.Effect = (int)permission.Effect;
        existing.Priority = permission.Priority;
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

    public async Task<bool> ExistsDuplicateAsync(
        Guid subjectUserId,
        Guid? projectId,
        string resourceType,
        string resourceIdentifier,
        string action,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsNoTracking().Where(p =>
            p.SubjectUserId == subjectUserId &&
            p.ProjectId == projectId &&
            p.ResourceType == resourceType &&
            p.ResourceIdentifier == resourceIdentifier &&
            p.Action == action);

        if (excludeId.HasValue)
            query = query.Where(p => p.Id != excludeId.Value);

        return await query.AnyAsync(cancellationToken);
    }
}
