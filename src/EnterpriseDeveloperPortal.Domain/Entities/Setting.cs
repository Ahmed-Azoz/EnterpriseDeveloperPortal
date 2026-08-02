namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents a named application configuration setting.
/// Settings that begin with the prefix <c>"FeatureFlag:"</c> are treated as feature toggles
/// by the administration layer.
/// </summary>
public class Setting
{
    /// <summary>Gets or sets the unique identifier for this setting.</summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the setting key.  Keys are unique across the settings table and are
    /// used as the primary lookup field (e.g. <c>"SmtpHost"</c> or <c>"FeatureFlag:NewDashboard"</c>).
    /// </summary>
    public string Key { get; set; } = null!;

    /// <summary>Gets or sets the setting value stored as a string.</summary>
    public string Value { get; set; } = null!;

    /// <summary>Gets or sets an optional description explaining the setting's purpose.</summary>
    public string? Description { get; set; }
}
