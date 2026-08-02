namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public abstract class BaseEntity<TKey>
{
    public TKey Id { get; set; } = default!;
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
    public DateTime? LastModificationTime { get; set; }
    public bool IsDeleted { get; set; }
}
