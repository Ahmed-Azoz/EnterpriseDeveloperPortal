namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Base persistence entity carrying a strongly-typed primary key and the standard soft-delete /
/// audit timestamp columns written by <c>ApplicationDbContext.SaveChangesAsync</c>.
/// Every EF Core entity table maps to a class that inherits this type.
/// </summary>
/// <typeparam name="TKey">The type of the primary key (e.g. <see cref="Guid"/>).</typeparam>
public abstract class BaseEntity<TKey>
{
    /// <summary>Gets or sets the entity's primary key.</summary>
    public TKey Id { get; set; } = default!;

    /// <summary>Gets or sets the UTC date and time at which this row was created.</summary>
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    /// <summary>Gets or sets the UTC date and time at which this row was last modified, or <see langword="null"/> if never modified.</summary>
    public DateTime? LastModificationTime { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this row has been soft-deleted.
    /// A global query filter in <c>ApplicationDbContext</c> excludes rows where this flag is <see langword="true"/>.
    /// </summary>
    public bool IsDeleted { get; set; }
}
