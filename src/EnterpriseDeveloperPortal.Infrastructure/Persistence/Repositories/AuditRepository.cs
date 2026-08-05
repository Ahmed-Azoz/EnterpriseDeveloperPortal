using Microsoft.EntityFrameworkCore;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using PE = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class AuditRepository : IAuditRepository
{
    private readonly ApplicationDbContext _context;

    public AuditRepository(ApplicationDbContext context) => _context = context;

    public async Task AddAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        var entity = new PE.AuditRecord
        {
            Id                     = record.Id == default ? Guid.NewGuid() : record.Id,
            EventType              = record.EventType.ToString(),
            Timestamp              = record.Timestamp,
            UserId                 = record.UserId,
            UserName               = record.UserName,
            ResourceType           = record.ResourceType,
            ResourceIdentifier     = record.ResourceIdentifier,
            Action                 = record.Action,
            ProjectId              = record.ProjectId,
            EnvironmentId          = record.EnvironmentId,
            OldValuesJson          = record.OldValuesJson,
            NewValuesJson          = record.NewValuesJson,
            DeletedSnapshotJson    = record.DeletedSnapshotJson,
            ExecutionTimeMs        = record.ExecutionTimeMs,
            ExecutionDurationTicks = record.ExecutionDuration?.Ticks,
            ConnectionName         = record.ConnectionName,
            Browser                = record.Browser,
            IpAddress              = record.IpAddress,
            CorrelationId          = record.CorrelationId,
            Endpoint               = record.Endpoint,
            ReplayData             = record.ReplayData,
        };

        await _context.Set<PE.AuditRecord>().AddAsync(entity, cancellationToken);
    }

    public async Task<AuditRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await _context.Set<PE.AuditRecord>()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        return e is null ? null : MapToRecord(e);
    }

    public async Task<IReadOnlyList<AuditRecord>> QueryAsync(
        DateTime? from             = null,
        DateTime? to               = null,
        Guid?     userId           = null,
        string?   eventType        = null,
        CancellationToken cancellationToken = default)
    {
        var q = _context.Set<PE.AuditRecord>().AsNoTracking().AsQueryable();

        if (from.HasValue)                    q = q.Where(a => a.Timestamp >= from.Value);
        if (to.HasValue)                      q = q.Where(a => a.Timestamp <= to.Value);
        if (userId.HasValue)                  q = q.Where(a => a.UserId == userId.Value);
        if (!string.IsNullOrEmpty(eventType)) q = q.Where(a => a.EventType == eventType);

        var list = await q.OrderByDescending(a => a.Timestamp).ToListAsync(cancellationToken);
        return list.Select(MapToRecord).ToList();
    }

    private static AuditRecord MapToRecord(PE.AuditRecord e) => new()
    {
        Id                  = e.Id,
        EventType           = Enum.TryParse<AuditEventType>(e.EventType, out var et)
                              ? et : AuditEventType.Administration,
        Timestamp           = e.Timestamp,
        UserId              = e.UserId,
        UserName            = e.UserName,
        ResourceType        = e.ResourceType,
        ResourceIdentifier  = e.ResourceIdentifier,
        Action              = e.Action,
        ProjectId           = e.ProjectId,
        EnvironmentId       = e.EnvironmentId,
        OldValuesJson       = e.OldValuesJson,
        NewValuesJson       = e.NewValuesJson,
        DeletedSnapshotJson = e.DeletedSnapshotJson,
        ExecutionTimeMs     = e.ExecutionTimeMs,
        ExecutionDuration   = e.ExecutionDurationTicks.HasValue
                              ? TimeSpan.FromTicks(e.ExecutionDurationTicks.Value)
                              : null,
        ConnectionName      = e.ConnectionName,
        Browser             = e.Browser,
        IpAddress           = e.IpAddress,
        CorrelationId       = e.CorrelationId,
        Endpoint            = e.Endpoint,
        ReplayData          = e.ReplayData,
    };
}
