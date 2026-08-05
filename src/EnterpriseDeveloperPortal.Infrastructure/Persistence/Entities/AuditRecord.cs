namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>aud.Audits</c> table.
/// Contains one row per auditable event; created exclusively by <c>AuditService</c>.
/// </summary>
public class AuditRecord : BaseEntity<Guid>
{
    public string    EventType           { get; set; } = null!;
    public DateTime  Timestamp           { get; set; }
    public Guid?     UserId              { get; set; }
    public string?   UserName            { get; set; }
    public string?   ResourceType        { get; set; }
    public string?   ResourceIdentifier  { get; set; }
    public string?   Action              { get; set; }

    // ── Project / environment context (Sprint 1) ──────────────────────────────
    public Guid?     ProjectId           { get; set; }
    public Guid?     EnvironmentId       { get; set; }

    // ── Payload snapshots ─────────────────────────────────────────────────────
    public string?   OldValuesJson       { get; set; }
    public string?   NewValuesJson       { get; set; }
    public string?   DeletedSnapshotJson { get; set; }

    // ── Performance ───────────────────────────────────────────────────────────
    public long      ExecutionTimeMs     { get; set; }

    /// <summary>Precise execution duration in ticks (stored as bigint). Null when not measured.</summary>
    public long?     ExecutionDurationTicks { get; set; }

    // ── Connection context (Sprint 1) ─────────────────────────────────────────
    public string?   ConnectionName      { get; set; }

    // ── Request metadata ──────────────────────────────────────────────────────
    public string?   Browser             { get; set; }
    public string?   IpAddress           { get; set; }
    public string?   CorrelationId       { get; set; }
    public string?   Endpoint            { get; set; }
    public string?   ReplayData          { get; set; }
}
