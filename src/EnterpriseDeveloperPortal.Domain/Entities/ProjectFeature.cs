namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Per-environment feature-flag configuration for a <see cref="ProjectEnvironment"/>.
/// Each flag independently enables or disables a capability of the portal for that environment.
/// </summary>
public class ProjectFeature
{
    public Guid EnvironmentId      { get; set; }
    public bool SqlExplorerEnabled { get; set; }
    public bool ApiExplorerEnabled { get; set; }
    public bool UpdateEnabled      { get; set; }
    public bool DeleteEnabled      { get; set; }
    public bool AuditEnabled       { get; set; }
    public bool ExportEnabled      { get; set; }
}
