using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Services;

/// <summary>
/// Standalone audit writer.  RecordAsync stages the record AND commits it immediately
/// via IUnitOfWork so audit entries persist regardless of any outer transaction context.
/// Command/query handlers that already own a UoW transaction can call IAuditRepository
/// directly and commit once for both the domain change and the audit record.
/// </summary>
/// <summary>
/// Application service that creates and persists <see cref="AuditRecord"/> instances.
/// Called by controllers and other services to record auditable events; each call commits immediately
/// so that audit records are never silently lost inside a surrounding transaction.
/// </summary>
public class AuditService
{
    private readonly IAuditRepository _repo;
    private readonly IUnitOfWork _unitOfWork;

    public AuditService(IAuditRepository repo, IUnitOfWork unitOfWork)
    {
        _repo       = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task RecordAsync(
        AuditEventType eventType,
        Guid?   userId,
        string? userName,
        string? resourceType,
        string? resourceId,
        string? action,
        object? oldValue,
        object? newValue,
        string? endpoint      = null,
        string? ip            = null,
        string? browser       = null,
        string? correlationId = null,
        string? replayData    = null)
    {
        var record = new AuditRecord
        {
            Id                  = Guid.NewGuid(),
            EventType           = eventType,
            Timestamp           = DateTime.UtcNow,
            UserId              = userId,
            UserName            = userName,
            ResourceType        = resourceType,
            ResourceIdentifier  = resourceId,
            Action              = action,
            OldValuesJson       = oldValue is null ? null : System.Text.Json.JsonSerializer.Serialize(oldValue),
            NewValuesJson       = newValue is null ? null : System.Text.Json.JsonSerializer.Serialize(newValue),
            DeletedSnapshotJson = eventType == AuditEventType.Delete
                ? System.Text.Json.JsonSerializer.Serialize(oldValue)
                : null,
            ExecutionTimeMs = 0,
            Browser         = browser,
            IpAddress       = ip,
            CorrelationId   = correlationId,
            Endpoint        = endpoint,
            ReplayData      = replayData
        };

        await _repo.AddAsync(record);
        await _unitOfWork.SaveChangesAsync(); // commit standalone — audit records must not be silently lost
    }
}
