using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class PermissionEntity : BaseEntity<Guid>
{
    public Guid? ProjectId { get; set; }
    public string ResourceType { get; set; } = null!;
    public string ResourceIdentifier { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string? Description { get; set; }
}
