using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class RoleEntity : BaseEntity<Guid>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
