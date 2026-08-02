using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class Category : AuditableEntity<Guid>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
