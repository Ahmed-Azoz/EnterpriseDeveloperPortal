namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Enumerates the broad categories of auditable events recorded by the system.
/// </summary>
public enum AuditEventType
{
    /// <summary>A user authentication event (sign-in or sign-out).</summary>
    Login,

    /// <summary>A read/query operation on a protected resource.</summary>
    Select,

    /// <summary>A mutation of an existing resource.</summary>
    Update,

    /// <summary>A removal of a resource.</summary>
    Delete,

    /// <summary>An outbound or inbound API call.</summary>
    ApiCall,

    /// <summary>An administrative action such as configuration change or user management.</summary>
    Administration
}

/// <summary>
/// Domain entity that represents a single auditable event within the system.
/// Instances are created by <c>AuditService</c> and persisted via <c>IAuditRepository</c>.
/// </summary>
public class AuditRecord
{
    /// <summary>Gets or sets the unique identifier for this audit record.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the broad category of the event (e.g. <see cref="AuditEventType.Login"/>).</summary>
    public AuditEventType EventType { get; set; }

    /// <summary>Gets or sets the UTC date and time at which the event occurred.</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>Gets or sets the ID of the user who performed the action, or <see langword="null"/> for anonymous/system events.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Gets or sets the display name of the user who performed the action.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the type of the resource that was acted upon (e.g. <c>"Project"</c>).</summary>
    public string? ResourceType { get; set; }

    /// <summary>Gets or sets an identifier for the specific resource instance (e.g. the project name or its ID).</summary>
    public string? ResourceIdentifier { get; set; }

    /// <summary>Gets or sets the action that was performed (e.g. <c>"Create"</c>, <c>"Delete"</c>).</summary>
    public string? Action { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the resource's state before the operation.</summary>
    public string? OldValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot of the resource's state after the operation.</summary>
    public string? NewValuesJson { get; set; }

    /// <summary>Gets or sets a JSON snapshot preserved at the time a resource was deleted, enabling replays.</summary>
    public string? DeletedSnapshotJson { get; set; }

    /// <summary>Gets or sets the wall-clock execution time of the operation in milliseconds.</summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>Gets or sets the User-Agent string of the browser that initiated the request, if applicable.</summary>
    public string? Browser { get; set; }

    /// <summary>Gets or sets the originating IP address of the request.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Gets or sets the correlation ID used to trace the request across service boundaries.</summary>
    public string? CorrelationId { get; set; }

    /// <summary>Gets or sets the endpoint path that handled the request (e.g. <c>"/projects/create"</c>).</summary>
    public string? Endpoint { get; set; }

    /// <summary>
    /// Gets or sets serialised request or query data that can be used to replay the audited operation.
    /// </summary>
    public string? ReplayData { get; set; }
}
