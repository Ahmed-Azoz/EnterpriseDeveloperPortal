namespace EnterpriseDeveloperPortal.SharedKernel.Entities;

public abstract class BaseEntity<TKey>
{
    public TKey Id { get; protected set; } = default!;
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
    public DateTime? LastModificationTime { get; set; }
    public bool IsDeleted { get; set; }
}
