using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.Resources</c> table.
/// Represents a named, typed resource (Table / API / View) within a project environment
/// that authorization permissions are attached to.
/// </summary>
public class ResourceRecord : AuditableEntity<Guid>
{
    public Guid?        ProjectId     { get; set; }
    public Guid?        EnvironmentId { get; set; }

    /// <summary>Stored as int; see <see cref="Domain.Entities.ResourceType"/>.</summary>
    public int          ResourceType  { get; set; }

    public string       ResourceName  { get; set; } = null!;
    public string?      Description   { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    public Project?            Project     { get; set; }
    public ProjectEnvironment? Environment { get; set; }
}
