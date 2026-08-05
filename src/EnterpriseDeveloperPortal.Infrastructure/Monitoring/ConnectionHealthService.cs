using System.Collections.Concurrent;
using EnterpriseDeveloperPortal.Application.Monitoring;

namespace EnterpriseDeveloperPortal.Infrastructure.Monitoring;

/// <summary>
/// Singleton in-memory store for database connection health snapshots.
/// Probes are performed by <c>ConnectionHealthHostedService</c>.
/// </summary>
public sealed class ConnectionHealthService : IConnectionHealthService
{
    private readonly ConcurrentDictionary<Guid, ConnectionHealthRecord> _records = new();
    private readonly Application.Common.Settings.HealthCheckSettings    _cfg;

    public ConnectionHealthService(
        Microsoft.Extensions.Options.IOptions<Application.Common.Settings.PortalSettings> settings)
    {
        _cfg = settings.Value.HealthChecks;
    }

    public IReadOnlyList<ConnectionHealthRecord> GetAll()
        => _records.Values.OrderBy(r => r.EnvironmentName).ToList().AsReadOnly();

    public ConnectionHealthRecord? Get(Guid environmentId)
        => _records.TryGetValue(environmentId, out var r) ? r : null;

    public void Record(Guid environmentId, string environmentName, bool success, long responseTimeMs, string? errorMessage = null)
    {
        var record = _records.GetOrAdd(environmentId, _ => new ConnectionHealthRecord
        {
            EnvironmentId   = environmentId,
            EnvironmentName = environmentName,
        });

        record.LastChecked    = DateTime.UtcNow;
        record.ResponseTimeMs = responseTimeMs;

        if (success)
        {
            record.LastSuccess   = DateTime.UtcNow;
            record.FailureCount  = 0;
            record.LastError     = null;
            record.Status        = ConnectionStatus.Online;
        }
        else
        {
            record.LastFailure  = DateTime.UtcNow;
            record.FailureCount++;
            record.LastError    = errorMessage;
            record.Status       = record.FailureCount >= _cfg.OfflineThresholdFailures
                ? ConnectionStatus.Offline
                : record.FailureCount >= _cfg.WarningThresholdFailures
                    ? ConnectionStatus.Warning
                    : ConnectionStatus.Warning;
        }
    }

    public int OnlineCount  => _records.Values.Count(r => r.Status == ConnectionStatus.Online);
    public int OfflineCount => _records.Values.Count(r => r.Status == ConnectionStatus.Offline);
    public int WarningCount => _records.Values.Count(r => r.Status == ConnectionStatus.Warning);
}
