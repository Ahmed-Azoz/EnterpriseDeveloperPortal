namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for a single connection-health probe result.
/// One row is written per environment per background-job execution cycle.
/// </summary>
public sealed class ConnectionHealthHistoryRecord
{
    public Guid     Id              { get; set; }
    public Guid     EnvironmentId   { get; set; }
    public string   EnvironmentName { get; set; } = string.Empty;
    public Guid?    ProjectId       { get; set; }
    public DateTime Timestamp       { get; set; }

    /// <summary>Online, Warning, or Offline.</summary>
    public string   Status          { get; set; } = string.Empty;
    public long     ResponseTimeMs  { get; set; }
    public string?  ErrorMessage    { get; set; }
    public int      FailureCount    { get; set; }
}
