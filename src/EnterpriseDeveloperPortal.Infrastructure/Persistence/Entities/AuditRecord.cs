using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>aud.Audits</c> table.
/// Contains one row per auditable event; created exclusively by <c>AuditService</c>.
/// </summary>
public class AuditRecord : BaseEntity<Guid>
{
    /// <summary>Gets or sets the string representation of the event type (e.g. <c>"Administration"</c>).</summary>
    public string EventType { get; set; } = null!;

    /// <summary>Gets or sets the UTC date and time at which the event occurred.</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>Gets or sets the ID of the user who triggered the event, or <see langword="null"/> for anonymous/system events.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Gets or sets the display name of the user who triggered the event.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the resource type affected by the event (e.g. <c>"Project"</c>).</summary>
    public string? ResourceType { get; set; }

    /// <summary>Gets or sets the specific resource identifier (e.g. project name or ID).</summary>
    public string? ResourceIdentifier { get; set; }

    /// <summary>Gets or sets the action description (e.g. <c>"Create"</c>, <c>"Delete"</c>).</summary>
    public string? Action { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the entity's state <i>before</i> the operation.</summary>
    public string? OldValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the entity's state <i>after</i> the operation.</summary>
    public string? NewValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot preserved when a resource was deleted, enabling replays.</summary>
    public string? DeletedSnapshotJson { get; set; }

    /// <summary>Gets or sets the wall-clock execution time of the audited operation in milliseconds.</summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>Gets or sets the User-Agent string of the browser that sent the request.</summary>
    public string? Browser { get; set; }

    /// <summary>Gets or sets the IP address of the client that sent the request.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Gets or sets the correlation ID used to trace the request across service boundaries.</summary>
    public string? CorrelationId { get; set; }

    /// <summary>Gets or sets the request endpoint path (e.g. <c>"/administration/settings"</c>).</summary>
    public string? Endpoint { get; set; }

    /// <summary>Gets or sets serialised data that can be used to replay the audited operation.</summary>
    public string? ReplayData { get; set; }
}
