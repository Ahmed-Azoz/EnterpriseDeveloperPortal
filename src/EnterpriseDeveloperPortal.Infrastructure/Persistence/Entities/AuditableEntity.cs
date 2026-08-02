namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Extends <see cref="BaseEntity{TKey}"/> with <c>CreatedBy</c> and <c>LastModifiedBy</c>
/// columns that are populated automatically by <c>ApplicationDbContext.SaveChangesAsync</c>
/// using the ambient <c>ICurrentUserService</c>.
/// </summary>
/// <typeparam name="TKey">The type of the primary key.</typeparam>
public abstract class AuditableEntity<TKey> : BaseEntity<TKey>
{
    /// <summary>Gets or sets the user identifier (name or subject claim) that created this row.</summary>
    public string? CreatedBy { get; set; }

    /// <summary>Gets or sets the user identifier (name or subject claim) that last modified this row.</summary>
    public string? LastModifiedBy { get; set; }
}
