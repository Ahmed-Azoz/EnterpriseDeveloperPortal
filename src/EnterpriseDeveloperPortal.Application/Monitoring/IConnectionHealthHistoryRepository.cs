namespace EnterpriseDeveloperPortal.Application.Monitoring;

/// <summary>Domain model for a single persisted connection-health probe result.</summary>
public sealed class ConnectionHealthHistoryEntry
{
    public Guid     Id              { get; set; }
    public Guid     EnvironmentId   { get; set; }
    public string   EnvironmentName { get; set; } = string.Empty;
    public Guid?    ProjectId       { get; set; }
    public DateTime Timestamp       { get; set; }
    public string   Status          { get; set; } = string.Empty;
    public long     ResponseTimeMs  { get; set; }
    public string?  ErrorMessage    { get; set; }
    public int      FailureCount    { get; set; }
}

/// <summary>
/// Persists one record per connection-health probe to the database.
/// Allows administrators to view historical trends beyond the current in-memory snapshot.
/// </summary>
public interface IConnectionHealthHistoryRepository
{
    Task AddAsync(ConnectionHealthHistoryEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<ConnectionHealthHistoryEntry>> GetByEnvironmentAsync(
        Guid environmentId, int count = 100, CancellationToken ct = default);
    Task<IReadOnlyList<ConnectionHealthHistoryEntry>> GetRecentAsync(
        int count = 200, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
