using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public sealed class ApiHealthHistoryRepository : IApiHealthHistoryRepository
{
    private readonly ApplicationDbContext _db;

    public ApiHealthHistoryRepository(ApplicationDbContext db) => _db = db;

    public Task AddAsync(ApiHealthHistoryEntry entry, CancellationToken ct = default)
    {
        _db.ApiHealthHistory.Add(new ApiHealthHistoryRecord
        {
            Id                  = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id,
            EnvironmentId       = entry.EnvironmentId,
            EnvironmentName     = entry.EnvironmentName,
            CheckedAt           = entry.CheckedAt,
            IsAvailable         = entry.IsAvailable,
            ResponseTimeMs      = entry.ResponseTimeMs,
            HttpStatusCode      = entry.HttpStatusCode,
            ConsecutiveFailures = entry.ConsecutiveFailures,
            ErrorMessage        = entry.ErrorMessage,
        });

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ApiHealthHistoryEntry>> GetByEnvironmentAsync(
        Guid environmentId, int count = 100, CancellationToken ct = default)
    {
        var records = await _db.ApiHealthHistory
            .AsNoTracking()
            .Where(r => r.EnvironmentId == environmentId)
            .OrderByDescending(r => r.CheckedAt)
            .Take(count)
            .ToListAsync(ct);

        return records.Select(Map).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyList<ApiHealthHistoryEntry>> GetRecentAsync(
        int count = 200, CancellationToken ct = default)
    {
        var records = await _db.ApiHealthHistory
            .AsNoTracking()
            .OrderByDescending(r => r.CheckedAt)
            .Take(count)
            .ToListAsync(ct);

        return records.Select(Map).ToList().AsReadOnly();
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    private static ApiHealthHistoryEntry Map(ApiHealthHistoryRecord r) => new()
    {
        Id                  = r.Id,
        EnvironmentId       = r.EnvironmentId,
        EnvironmentName     = r.EnvironmentName,
        CheckedAt           = r.CheckedAt,
        IsAvailable         = r.IsAvailable,
        ResponseTimeMs      = r.ResponseTimeMs,
        HttpStatusCode      = r.HttpStatusCode,
        ConsecutiveFailures = r.ConsecutiveFailures,
        ErrorMessage        = r.ErrorMessage,
    };
}
