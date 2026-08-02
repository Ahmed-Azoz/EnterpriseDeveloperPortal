namespace EnterpriseDeveloperPortal.Application.Administration.Dtos;

/// <summary>
/// Data-transfer object that represents a system configuration setting returned by query handlers.
/// </summary>
public class SettingDto
{
    /// <summary>Gets or sets the unique identifier of the setting.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the setting key (e.g. <c>"SmtpHost"</c> or <c>"FeatureFlag:NewDashboard"</c>).</summary>
    public string Key { get; set; } = null!;

    /// <summary>Gets or sets the setting value stored as a plain string.</summary>
    public string Value { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable description of the setting's purpose.</summary>
    public string? Description { get; set; }
}
