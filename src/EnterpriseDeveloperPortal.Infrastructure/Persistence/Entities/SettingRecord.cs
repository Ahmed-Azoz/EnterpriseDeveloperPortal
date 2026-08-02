using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>adm.Settings</c> table.
/// Settings with a key beginning <c>"FeatureFlag:"</c> are treated as feature toggles by the
/// administration layer.
/// </summary>
public class SettingRecord : BaseEntity<Guid>
{
    /// <summary>Gets or sets the unique setting key (e.g. <c>"SmtpHost"</c> or <c>"FeatureFlag:NewDashboard"</c>).</summary>
    public string Key { get; set; } = null!;

    /// <summary>Gets or sets the setting value stored as a plain string.</summary>
    public string Value { get; set; } = null!;

    /// <summary>Gets or sets an optional description explaining the setting's purpose.</summary>
    public string? Description { get; set; }
}
