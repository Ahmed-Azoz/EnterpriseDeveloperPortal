namespace EnterpriseDeveloperPortal.Application.Monitoring;

/// <summary>
/// Tracks the health of external API endpoints across all project environments.
/// State is held in memory and refreshed by the <c>ApiHealthHostedService</c> background job.
/// </summary>
public interface IApiHealthService
{
    /// <summary>Returns the latest health record for every tracked API environment.</summary>
    IReadOnlyList<ApiHealthRecord> GetAll();

    /// <summary>Returns the health record for a specific environment, or <see langword="null"/> if not yet checked.</summary>
    ApiHealthRecord? Get(Guid environmentId);

    /// <summary>Records the result of a single API health probe.</summary>
    void Record(Guid environmentId, string environmentName, string swaggerUrl, int statusCode, long responseTimeMs, bool success);

    /// <summary>Number of API environments currently reachable.</summary>
    int OnlineCount { get; }

    /// <summary>Number of API environments currently unreachable.</summary>
    int OfflineCount { get; }
}

/// <summary>In-memory health snapshot for a single project environment API.</summary>
public sealed class ApiHealthRecord
{
    public Guid     EnvironmentId        { get; init; }
    public string   EnvironmentName      { get; init; } = string.Empty;
    public string   SwaggerUrl           { get; init; } = string.Empty;
    public int      LastHttpStatus       { get; set; }
    public long     ResponseTimeMs       { get; set; }
    public bool     IsAvailable          { get; set; }
    public DateTime? LastSuccessfulCall  { get; set; }
    public int      ConsecutiveFailures  { get; set; }
    public DateTime LastChecked          { get; set; } = DateTime.UtcNow;

    /// <summary>Rolling availability computed from <c>ConsecutiveFailures</c>.</summary>
    public string StatusLabel => IsAvailable ? "Online" : ConsecutiveFailures >= 3 ? "Offline" : "Warning";
}
