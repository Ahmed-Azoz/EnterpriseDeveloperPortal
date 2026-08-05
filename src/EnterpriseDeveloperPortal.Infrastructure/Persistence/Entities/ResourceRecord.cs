using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.Resources</c> table.
/// Represents a named, typed resource (Table / View / API) within a project environment.
/// Resources are discovered automatically by <c>IResourceDiscoveryService</c> — never
/// created manually.
/// </summary>
public class ResourceRecord : AuditableEntity<Guid>
{
    public Guid?  ProjectId     { get; set; }
    public Guid?  EnvironmentId { get; set; }

    /// <summary>Stored as int; see <see cref="Domain.Entities.ResourceType"/>.</summary>
    public int    ResourceType  { get; set; }

    /// <summary>Table/view name or API endpoint path.</summary>
    public string ResourceName  { get; set; } = null!;

    public string? Description  { get; set; }

    // ── Discovery metadata ────────────────────────────────────────────────────

    /// <summary>"Database" or "API".</summary>
    public string? Source        { get; set; }

    /// <summary>
    /// Whether this resource was found in the most recent synchronization run.
    /// Resources that disappear from the source are marked inactive but never deleted.
    /// </summary>
    public bool    IsActive      { get; set; } = true;

    /// <summary>UTC timestamp of the last synchronization that touched this record.</summary>
    public DateTime? LastSyncedAt { get; set; }

    /// <summary>
    /// JSON metadata for API resources: Method, Path, OperationId, Summary, Version.
    /// Null for database resources.
    /// </summary>
    public string? Metadata      { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    public Project?            Project     { get; set; }
    public ProjectEnvironment? Environment { get; set; }
}
