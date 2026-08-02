namespace EnterpriseDeveloperPortal.SharedKernel.Entities;

/// <summary>
/// Base entity type that carries a strongly-typed primary key and standard soft-delete / audit
/// timestamps shared by every persistence entity in the system.
/// </summary>
/// <typeparam name="TKey">The type of the primary key (e.g. <see cref="Guid"/> or <see langword="int"/>).</typeparam>
public abstract class BaseEntity<TKey>
{
    /// <summary>Gets or sets the entity's primary key.</summary>
    public TKey Id { get; protected set; } = default!;

    /// <summary>Gets or sets the UTC date and time at which the entity was created.</summary>
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    /// <summary>Gets or sets the UTC date and time at which the entity was last modified, or <see langword="null"/> if it has never been modified.</summary>
    public DateTime? LastModificationTime { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the entity has been soft-deleted.
    /// Soft-deleted entities are filtered out by the global query filter registered in
    /// <c>ApplicationDbContext</c> and are never returned to callers.
    /// </summary>
    public bool IsDeleted { get; set; }
}
