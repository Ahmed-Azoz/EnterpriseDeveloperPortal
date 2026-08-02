using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Services;

public class AuditService
{
    private readonly IAuditRepository _repo;

    public AuditService(IAuditRepository repo)
    {
        _repo = repo;
    }

    public async Task RecordAsync(AuditEventType eventType, Guid? userId, string? userName, string? resourceType, string? resourceId, string? action, object? oldValue, object? newValue, string? endpoint = null, string? ip = null, string? browser = null, string? correlationId = null, string? replayData = null)
    {
        var record = new AuditRecord
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Timestamp = DateTime.UtcNow,
            UserId = userId,
            UserName = userName,
            ResourceType = resourceType,
            ResourceIdentifier = resourceId,
            Action = action,
            OldValuesJson = oldValue == null ? null : System.Text.Json.JsonSerializer.Serialize(oldValue),
            NewValuesJson = newValue == null ? null : System.Text.Json.JsonSerializer.Serialize(newValue),
            DeletedSnapshotJson = eventType == AuditEventType.Delete ? System.Text.Json.JsonSerializer.Serialize(oldValue) : null,
            ExecutionTimeMs = 0,
            Browser = browser,
            IpAddress = ip,
            CorrelationId = correlationId,
            Endpoint = endpoint,
            ReplayData = replayData
        };

        await _repo.AddAsync(record);
    }
}
