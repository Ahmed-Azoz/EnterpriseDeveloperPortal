namespace EnterpriseDeveloperPortal.Application.Auditing.Dtos;

/// <summary>
/// Data-transfer object that represents a single audit event returned by query handlers.
/// Maps from <c>AuditRecord</c> (domain) and is safe to return directly to callers.
/// </summary>
public class AuditDto
{
    /// <summary>Gets or sets the unique identifier of the audit record.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the string representation of the event type (e.g. <c>"Administration"</c>).</summary>
    public string EventType { get; set; } = null!;

    /// <summary>Gets or sets the UTC date and time at which the event occurred.</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>Gets or sets the ID of the user who performed the action, or <see langword="null"/> for anonymous/system events.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Gets or sets the display name of the user who performed the action.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the type of the resource that was acted upon.</summary>
    public string? ResourceType { get; set; }

    /// <summary>Gets or sets an identifier for the specific resource instance.</summary>
    public string? ResourceIdentifier { get; set; }

    /// <summary>Gets or sets the action that was performed.</summary>
    public string? Action { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the resource's state before the operation.</summary>
    public string? OldValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the resource's state after the operation.</summary>
    public string? NewValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot preserved at deletion time, enabling replays.</summary>
    public string? DeletedSnapshotJson { get; set; }

    /// <summary>Gets or sets the wall-clock execution time of the operation in milliseconds.</summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>Gets or sets the User-Agent string of the browser that sent the request.</summary>
    public string? Browser { get; set; }

    /// <summary>Gets or sets the IP address of the originating client.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Gets or sets the correlation ID for distributed tracing.</summary>
    public string? CorrelationId { get; set; }

    /// <summary>Gets or sets the endpoint path that handled the request.</summary>
    public string? Endpoint { get; set; }

    /// <summary>Gets or sets serialised data that can be used to replay the audited operation.</summary>
    public string? ReplayData { get; set; }
}
