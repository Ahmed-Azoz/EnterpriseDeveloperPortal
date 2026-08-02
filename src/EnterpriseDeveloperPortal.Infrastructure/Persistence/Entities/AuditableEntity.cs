namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public abstract class AuditableEntity<TKey> : BaseEntity<TKey>
{
    public string? CreatedBy { get; set; }
    public string? LastModifiedBy { get; set; }
}
