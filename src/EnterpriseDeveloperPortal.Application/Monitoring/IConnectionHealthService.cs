namespace EnterpriseDeveloperPortal.Application.Monitoring;

/// <summary>
/// Tracks the health of database connections across all project environments.
/// The service is a singleton; state is stored in memory and refreshed by the
/// <c>ConnectionHealthHostedService</c> background job.
/// </summary>
public interface IConnectionHealthService
{
    /// <summary>Returns the latest health record for every tracked environment.</summary>
    IReadOnlyList<ConnectionHealthRecord> GetAll();

    /// <summary>Returns the health record for a single environment, or <see langword="null"/> if not yet checked.</summary>
    ConnectionHealthRecord? Get(Guid environmentId);

    /// <summary>Records the result of a single connection health probe.</summary>
    void Record(Guid environmentId, string environmentName, bool success, long responseTimeMs, string? errorMessage = null);

    /// <summary>Number of environments currently considered Online (last check succeeded).</summary>
    int OnlineCount { get; }

    /// <summary>Number of environments currently considered Offline (last check failed repeatedly).</summary>
    int OfflineCount { get; }

    /// <summary>Number of environments currently in Warning state (intermittent failures).</summary>
    int WarningCount { get; }
}

/// <summary>Connection health status values.</summary>
public enum ConnectionStatus { Unknown, Online, Warning, Offline }

/// <summary>In-memory health snapshot for a single project environment database connection.</summary>
public sealed class ConnectionHealthRecord
{
    public Guid             EnvironmentId   { get; init; }
    public string           EnvironmentName { get; init; } = string.Empty;
    public ConnectionStatus Status          { get; set; } = ConnectionStatus.Unknown;
    public DateTime?        LastSuccess     { get; set; }
    public DateTime?        LastFailure     { get; set; }
    public long             ResponseTimeMs  { get; set; }
    public int              FailureCount    { get; set; }
    public string?          LastError       { get; set; }
    public DateTime         LastChecked     { get; set; } = DateTime.UtcNow;
}
