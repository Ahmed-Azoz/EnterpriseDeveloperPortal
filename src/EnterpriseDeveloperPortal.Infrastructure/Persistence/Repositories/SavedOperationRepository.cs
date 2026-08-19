using EnterpriseDeveloperPortal.Application.SavedOperations;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public sealed class SavedOperationRepository : ISavedOperationRepository
{
    private readonly ApplicationDbContext _db;

    public SavedOperationRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<SavedOperation>> GetByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var records = await _db.SavedOperations
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.LastUsedAt ?? s.CreatedAt)
            .ToListAsync(ct);
        return records.Select(Map).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyList<SavedOperation>> GetFavoritesByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var records = await _db.SavedOperations
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.IsFavorite)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
        return records.Select(Map).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyList<SavedOperation>> GetRecentByUserAsync(Guid userId, int count = 10, CancellationToken ct = default)
    {
        var records = await _db.SavedOperations
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.LastUsedAt.HasValue)
            .OrderByDescending(s => s.LastUsedAt)
            .Take(count)
            .ToListAsync(ct);
        return records.Select(Map).ToList().AsReadOnly();
    }

    public async Task<SavedOperation?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var record = await _db.SavedOperations.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        return record is null ? null : Map(record);
    }

    public async Task AddAsync(SavedOperation operation, CancellationToken ct = default)
    {
        var record = MapToRecord(operation);
        _db.SavedOperations.Add(record);
        await _db.SaveChangesAsync(ct);

        // Propagate the generated ID (and any DB-populated defaults) back to the
        // caller's domain object so the API response reflects the persisted record.
        operation.Id        = record.Id;
        operation.CreatedAt = record.CreatedAt;
    }

    public async Task UpdateAsync(SavedOperation operation, CancellationToken ct = default)
    {
        var record = await _db.SavedOperations.FirstOrDefaultAsync(s => s.Id == operation.Id, ct);
        if (record is null) return;
        record.Name          = operation.Name;
        record.OperationData = operation.OperationData;
        record.IsFavorite    = operation.IsFavorite;
        record.LastUsedAt    = operation.LastUsedAt;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var record = await _db.SavedOperations.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (record is null) return;
        record.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    private static SavedOperation Map(SavedOperationRecord r) => new()
    {
        Id            = r.Id,
        UserId        = r.UserId,
        Type          = (SavedOperationType)r.Type,
        ProjectId     = r.ProjectId,
        EnvironmentId = r.EnvironmentId,
        Name          = r.Name,
        OperationData = r.OperationData,
        IsFavorite    = r.IsFavorite,
        CreatedAt     = r.CreatedAt,
        LastUsedAt    = r.LastUsedAt,
    };

    private static SavedOperationRecord MapToRecord(SavedOperation o) => new()
    {
        Id            = o.Id == Guid.Empty ? Guid.NewGuid() : o.Id,
        UserId        = o.UserId,
        Type          = (int)o.Type,
        ProjectId     = o.ProjectId,
        EnvironmentId = o.EnvironmentId,
        Name          = o.Name,
        OperationData = o.OperationData,
        IsFavorite    = o.IsFavorite,
        CreatedAt     = o.CreatedAt == default ? DateTime.UtcNow : o.CreatedAt,
        LastUsedAt    = o.LastUsedAt,
    };
}
