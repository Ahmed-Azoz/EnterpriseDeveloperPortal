namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for per-environment feature flags.
/// Uses <see cref="EnvironmentId"/> as both primary key and foreign key to
/// <see cref="ProjectEnvironment"/> (1-to-1 shared-primary-key pattern).
/// </summary>
public class ProjectFeature
{
    /// <summary>Primary key — shared with the parent <see cref="ProjectEnvironment"/>.</summary>
    public Guid EnvironmentId      { get; set; }
    public ProjectEnvironment Environment { get; set; } = null!;

    public bool SqlExplorerEnabled { get; set; }
    public bool ApiExplorerEnabled { get; set; }
    public bool UpdateEnabled      { get; set; }
    public bool DeleteEnabled      { get; set; }
    public bool AuditEnabled       { get; set; }
    public bool ExportEnabled      { get; set; }
}
