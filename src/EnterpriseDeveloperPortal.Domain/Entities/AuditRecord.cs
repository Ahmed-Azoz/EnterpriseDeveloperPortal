namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Enumerates the broad categories of auditable events recorded by the system.
/// </summary>
public enum AuditEventType
{
    Login          = 1,
    Select         = 2,
    Update         = 3,
    Delete         = 4,
    ApiCall        = 5,
    Administration = 6,
}

/// <summary>
/// Domain entity that represents a single auditable event within the system.
/// Instances are created by <c>AuditService</c> and persisted via <c>IAuditRepository</c>.
/// </summary>
public class AuditRecord
{
    public Guid           Id                  { get; set; }
    public AuditEventType EventType           { get; set; }
    public DateTime       Timestamp           { get; set; }
    public Guid?          UserId              { get; set; }
    public string?        UserName            { get; set; }

    // ── Resource context ──────────────────────────────────────────────────────
    public string?        ResourceType        { get; set; }
    public string?        ResourceIdentifier  { get; set; }
    public string?        Action              { get; set; }

    // ── Project / environment context (Sprint 1 extension) ────────────────────
    /// <summary>The project this event was performed in, if applicable.</summary>
    public Guid?          ProjectId           { get; set; }

    /// <summary>The environment (Production / PreProduction) this event was performed in.</summary>
    public Guid?          EnvironmentId       { get; set; }

    // ── Payload snapshots ─────────────────────────────────────────────────────
    public string?        OldValuesJson       { get; set; }
    public string?        NewValuesJson       { get; set; }
    public string?        DeletedSnapshotJson { get; set; }

    // ── Performance ───────────────────────────────────────────────────────────
    /// <summary>Wall-clock execution time of the audited operation in milliseconds (legacy field).</summary>
    public long           ExecutionTimeMs     { get; set; }

    /// <summary>Precise execution duration of the audited operation (Sprint 1 extension).</summary>
    public TimeSpan?      ExecutionDuration   { get; set; }

    // ── Connection context (Sprint 1 extension) ───────────────────────────────
    /// <summary>
    /// The logical name of the database connection used (e.g. <c>"LicensePortal.Production"</c>).
    /// Populated by DatabaseConnectionFactory when a project database is accessed.
    /// </summary>
    public string?        ConnectionName      { get; set; }

    // ── Request metadata ──────────────────────────────────────────────────────
    public string?        Browser             { get; set; }
    public string?        IpAddress           { get; set; }
    public string?        CorrelationId       { get; set; }
    public string?        Endpoint            { get; set; }
    public string?        ReplayData          { get; set; }
}
