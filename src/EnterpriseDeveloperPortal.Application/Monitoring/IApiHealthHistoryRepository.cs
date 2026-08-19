namespace EnterpriseDeveloperPortal.Application.Monitoring;

/// <summary>Domain model for a single persisted API-health probe result.</summary>
public sealed class ApiHealthHistoryEntry
{
    public Guid     Id                  { get; set; }
    public Guid     EnvironmentId       { get; set; }
    public string   EnvironmentName     { get; set; } = string.Empty;
    public DateTime CheckedAt           { get; set; }
    public bool     IsAvailable         { get; set; }
    public long     ResponseTimeMs      { get; set; }
    public int?     HttpStatusCode      { get; set; }
    public int      ConsecutiveFailures { get; set; }
    public string?  ErrorMessage        { get; set; }
}

/// <summary>
/// Persists one record per API-health probe to the database.
/// Allows administrators to view historical trends beyond the current in-memory snapshot.
/// </summary>
public interface IApiHealthHistoryRepository
{
    Task AddAsync(ApiHealthHistoryEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<ApiHealthHistoryEntry>> GetByEnvironmentAsync(
        Guid environmentId, int count = 100, CancellationToken ct = default);
    Task<IReadOnlyList<ApiHealthHistoryEntry>> GetRecentAsync(
        int count = 200, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
