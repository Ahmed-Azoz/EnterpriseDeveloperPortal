using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Services;

/// <summary>
/// Application service that creates and persists <see cref="AuditRecord"/> instances.
/// Each call commits immediately via <see cref="IUnitOfWork"/> so audit entries persist
/// regardless of any surrounding transaction context.
/// </summary>
public class AuditService
{
    private readonly IAuditRepository _repo;
    private readonly IUnitOfWork      _unitOfWork;

    public AuditService(IAuditRepository repo, IUnitOfWork unitOfWork)
    {
        _repo       = repo;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Records an auditable event. All parameters after <paramref name="newValue"/>
    /// are optional and do not break existing call sites.
    /// </summary>
    public async Task RecordAsync(
        AuditEventType eventType,
        Guid?          userId,
        string?        userName,
        string?        resourceType,
        string?        resourceId,
        string?        action,
        object?        oldValue,
        object?        newValue,
        // ── optional context ──────────────────────────────────────────────────
        string?        endpoint          = null,
        string?        ip                = null,
        string?        browser           = null,
        string?        correlationId     = null,
        string?        replayData        = null,
        // ── Sprint 1 extensions ───────────────────────────────────────────────
        Guid?          projectId         = null,
        Guid?          environmentId     = null,
        TimeSpan?      executionDuration = null,
        string?        connectionName    = null)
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
            ProjectId           = projectId,
            EnvironmentId       = environmentId,
            ExecutionDuration   = executionDuration,
            ExecutionTimeMs     = executionDuration.HasValue
                                  ? (long)executionDuration.Value.TotalMilliseconds
                                  : 0,
            ConnectionName      = connectionName,
            OldValuesJson       = oldValue is null
                                  ? null
                                  : System.Text.Json.JsonSerializer.Serialize(oldValue),
            NewValuesJson       = newValue is null
                                  ? null
                                  : System.Text.Json.JsonSerializer.Serialize(newValue),
            DeletedSnapshotJson = eventType == AuditEventType.Delete
                                  ? System.Text.Json.JsonSerializer.Serialize(oldValue)
                                  : null,
            Browser             = browser,
            IpAddress           = ip,
            CorrelationId       = correlationId,
            Endpoint            = endpoint,
            ReplayData          = replayData,
        };

        await _repo.AddAsync(record);
        await _unitOfWork.SaveChangesAsync();
    }
}
