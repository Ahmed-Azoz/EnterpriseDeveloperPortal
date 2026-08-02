using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class SettingEntity : BaseEntity<Guid>
{
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }
}
