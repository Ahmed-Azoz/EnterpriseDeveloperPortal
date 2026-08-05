using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public sealed class ConnectionHealthHistoryRepository : IConnectionHealthHistoryRepository
{
    private readonly ApplicationDbContext _db;

    public ConnectionHealthHistoryRepository(ApplicationDbContext db) => _db = db;

    public async Task AddAsync(ConnectionHealthHistoryEntry entry, CancellationToken ct = default)
    {
        _db.ConnectionHealthHistory.Add(new ConnectionHealthHistoryRecord
        {
            Id              = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id,
            EnvironmentId   = entry.EnvironmentId,
            EnvironmentName = entry.EnvironmentName,
            ProjectId       = entry.ProjectId,
            Timestamp       = entry.Timestamp,
            Status          = entry.Status,
            ResponseTimeMs  = entry.ResponseTimeMs,
            ErrorMessage    = entry.ErrorMessage,
            FailureCount    = entry.FailureCount,
        });
    }

    public async Task<IReadOnlyList<ConnectionHealthHistoryEntry>> GetByEnvironmentAsync(
        Guid environmentId, int count = 100, CancellationToken ct = default)
    {
        var records = await _db.ConnectionHealthHistory
            .AsNoTracking()
            .Where(r => r.EnvironmentId == environmentId)
            .OrderByDescending(r => r.Timestamp)
            .Take(count)
            .ToListAsync(ct);

        return records.Select(Map).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyList<ConnectionHealthHistoryEntry>> GetRecentAsync(
        int count = 200, CancellationToken ct = default)
    {
        var records = await _db.ConnectionHealthHistory
            .AsNoTracking()
            .OrderByDescending(r => r.Timestamp)
            .Take(count)
            .ToListAsync(ct);

        return records.Select(Map).ToList().AsReadOnly();
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    private static ConnectionHealthHistoryEntry Map(ConnectionHealthHistoryRecord r) => new()
    {
        Id              = r.Id,
        EnvironmentId   = r.EnvironmentId,
        EnvironmentName = r.EnvironmentName,
        ProjectId       = r.ProjectId,
        Timestamp       = r.Timestamp,
        Status          = r.Status,
        ResponseTimeMs  = r.ResponseTimeMs,
        ErrorMessage    = r.ErrorMessage,
        FailureCount    = r.FailureCount,
    };
}
