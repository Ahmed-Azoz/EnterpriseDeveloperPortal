namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for a single API-health probe result.
/// One row is written per environment per background-job execution cycle.
/// </summary>
public sealed class ApiHealthHistoryRecord
{
    public Guid     Id                  { get; set; }
    public Guid     EnvironmentId       { get; set; }
    public string   EnvironmentName     { get; set; } = string.Empty;
    public DateTime CheckedAt           { get; set; }

    /// <summary>Online or Offline.</summary>
    public bool     IsAvailable         { get; set; }
    public long     ResponseTimeMs      { get; set; }
    public int?     HttpStatusCode      { get; set; }
    public int      ConsecutiveFailures { get; set; }
    public string?  ErrorMessage        { get; set; }
}
