using EnterpriseDeveloperPortal.SharedKernel.Entities;

namespace EnterpriseDeveloperPortal.SharedKernel.Interfaces;

/// <summary>
/// Generic repository contract that defines the minimum CRUD surface for all persistence-backed
/// entities.  Concrete repositories extend this interface with domain-specific query methods.
/// </summary>
/// <typeparam name="TEntity">The entity type managed by this repository.  Must derive from <see cref="BaseEntity{TKey}"/>.</typeparam>
/// <typeparam name="TKey">The type of the entity's primary key.</typeparam>
public interface IRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    /// <summary>
    /// Retrieves a <b>tracked</b> entity by its primary key, or <see langword="null"/> if it does
    /// not exist or has been soft-deleted.  Use this overload in command handlers that may
    /// subsequently call <c>Update</c> or <c>Remove</c> on the returned entity.
    /// </summary>
    /// <param name="id">The primary key to look up.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all non-deleted entities in an unspecified order.
    /// For large data sets, prefer a domain-specific query method that applies pagination.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new entity for insertion; changes are persisted on the next <c>SaveChangesAsync</c> call.</summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Marks an existing entity as modified; changes are persisted on the next <c>SaveChangesAsync</c> call.</summary>
    /// <param name="entity">The entity to update.</param>
    void Update(TEntity entity);

    /// <summary>Stages an entity for soft-deletion; changes are persisted on the next <c>SaveChangesAsync</c> call.</summary>
    /// <param name="entity">The entity to remove.</param>
    void Remove(TEntity entity);
}
