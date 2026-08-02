using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class AuditEntity : BaseEntity<Guid>
{
    public string EventType { get; set; } = null!;
    public DateTime Timestamp { get; set; }

    public Guid? UserId { get; set; }
    public string? UserName { get; set; }

    public string? ResourceType { get; set; }
    public string? ResourceIdentifier { get; set; }
    public string? Action { get; set; }

    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? DeletedSnapshotJson { get; set; }

    public long ExecutionTimeMs { get; set; }
    public string? Browser { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public string? Endpoint { get; set; }

    public string? ReplayData { get; set; }
}
