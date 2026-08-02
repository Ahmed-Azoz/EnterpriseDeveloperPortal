namespace EnterpriseDeveloperPortal.Domain.Entities;

public enum AuditEventType
{
    Login,
    Select,
    Update,
    Delete,
    ApiCall,
    Administration
}

public class AuditRecord
{
    public Guid Id { get; set; }
    public AuditEventType EventType { get; set; }
    public DateTime Timestamp { get; set; }

    public Guid? UserId { get; set; }
    public string? UserName { get; set; }

    public string? ResourceType { get; set; }
    public string? ResourceIdentifier { get; set; }
    public string? Action { get; set; }

    // JSON snapshots
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? DeletedSnapshotJson { get; set; }

    // Context
    public long ExecutionTimeMs { get; set; }
    public string? Browser { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public string? Endpoint { get; set; }

    // For replays (store query or request info)
    public string? ReplayData { get; set; }
}
