using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Interfaces;

/// <summary>
/// Internal Infrastructure repository contract backed by EF Core persistence entities.
/// Mirrors the shape of <see cref="SharedKernel.Interfaces.IRepository{TEntity,TKey}"/> but is
/// constrained to <see cref="BaseEntity{TKey}"/> from the Infrastructure layer.
/// </summary>
/// <typeparam name="TEntity">The persistence entity type.</typeparam>
/// <typeparam name="TKey">The type of the primary key.</typeparam>
public interface IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    /// <summary>Retrieves a tracked entity by its primary key, or <see langword="null"/> if not found.</summary>
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted entities as an unordered list.</summary>
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new entity for insertion.</summary>
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Marks an existing entity as modified.</summary>
    void Update(TEntity entity);

    /// <summary>Stages an entity for soft-deletion.</summary>
    void Remove(TEntity entity);
}
