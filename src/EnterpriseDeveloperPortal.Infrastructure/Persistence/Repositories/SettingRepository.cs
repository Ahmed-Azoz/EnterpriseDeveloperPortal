using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class SettingRepository : GenericRepository<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity, Guid>, Application.Administration.Interfaces.ISettingRepository
{
    public SettingRepository(EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext context) : base(context) { }

    private static EnterpriseDeveloperPortal.Domain.Entities.Setting MapToDomain(EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity e)
        => new EnterpriseDeveloperPortal.Domain.Entities.Setting { Id = e.Id, Key = e.Key, Value = e.Value, Description = e.Description };

    private static EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity MapToPersistence(EnterpriseDeveloperPortal.Domain.Entities.Setting d)
        => new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity { Id = d.Id == default ? Guid.NewGuid() : d.Id, Key = d.Key, Value = d.Value, Description = d.Description };

    /// <summary>
    /// Tracked lookup — for use by command (write) handlers.
    /// FindAsync populates the context identity map, eliminating a second DB roundtrip when
    /// the same key is fetched inside UpdateAsync / RemoveAsync on the same request.
    /// </summary>
    public async Task<EnterpriseDeveloperPortal.Domain.Entities.Setting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await base.GetByIdAsync(id, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    /// <summary>
    /// Untracked lookup — for use by read-only query handlers.
    /// </summary>
    public async Task<EnterpriseDeveloperPortal.Domain.Entities.Setting?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await FindByIdReadOnlyAsync(id, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    /// <summary>Read-only key lookup; uses <c>AsNoTracking</c> for query efficiency.</summary>
    public async Task<EnterpriseDeveloperPortal.Domain.Entities.Setting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        var e = await _dbSet.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (e == null) return null;
        return MapToDomain(e);
    }

    public async Task<IReadOnlyList<EnterpriseDeveloperPortal.Domain.Entities.Setting>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddAsync(EnterpriseDeveloperPortal.Domain.Entities.Setting setting, CancellationToken cancellationToken = default)
    {
        var p = MapToPersistence(setting);
        await base.AddAsync(p, cancellationToken);
    }

    public async Task UpdateAsync(EnterpriseDeveloperPortal.Domain.Entities.Setting setting, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { setting.Id }, cancellationToken);
        if (existing == null) return;
        existing.Key = setting.Key;
        existing.Value = setting.Value;
        existing.Description = setting.Description;
        base.Update(existing);
    }

    public async Task RemoveAsync(EnterpriseDeveloperPortal.Domain.Entities.Setting setting, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { setting.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }
}
