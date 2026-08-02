using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class GenericRepository<TEntity, TKey> : IGenericRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<TEntity> _dbSet;
    // No-op: ensure file is saved after changes

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<TEntity>();
    }

    /// <summary>
    /// Returns a tracked entity for use in command (write) paths.
    /// EF's identity map means a second FindAsync for the same key within the same request
    /// is served from cache — do not change this to AsNoTracking.
    /// </summary>
    public virtual async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FindAsync(new object[] { id }, cancellationToken);
    }

    /// <summary>
    /// Returns an untracked entity for use in read-only query paths.
    /// Uses AsNoTracking to avoid change-tracker overhead when the caller will not call
    /// SaveChangesAsync on this entity.
    /// </summary>
    protected async Task<TEntity?> FindByIdReadOnlyAsync(TKey id, CancellationToken cancellationToken = default)
    {
        // e.Id is declared on BaseEntity<TKey> so this lambda translates directly to SQL.
        return await _dbSet.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id!.Equals(id), cancellationToken);
    }

    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // Read-only queries should use AsNoTracking for performance when entities are not updated in the same context
        return await _dbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
    }

    public virtual void Update(TEntity entity)
    {
        _dbSet.Update(entity);
    }

    public virtual void Remove(TEntity entity)
    {
        _dbSet.Remove(entity);
    }
}
