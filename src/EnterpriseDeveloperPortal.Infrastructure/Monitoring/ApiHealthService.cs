using System.Collections.Concurrent;
using EnterpriseDeveloperPortal.Application.Monitoring;

namespace EnterpriseDeveloperPortal.Infrastructure.Monitoring;

/// <summary>
/// Singleton in-memory store for API health snapshots.
/// Probes are performed by <c>ApiHealthHostedService</c>.
/// </summary>
public sealed class ApiHealthService : IApiHealthService
{
    private readonly ConcurrentDictionary<Guid, ApiHealthRecord> _records = new();

    public IReadOnlyList<ApiHealthRecord> GetAll()
        => _records.Values.OrderBy(r => r.EnvironmentName).ToList().AsReadOnly();

    public ApiHealthRecord? Get(Guid environmentId)
        => _records.TryGetValue(environmentId, out var r) ? r : null;

    public void Record(Guid environmentId, string environmentName, string swaggerUrl,
                       int statusCode, long responseTimeMs, bool success)
    {
        var record = _records.GetOrAdd(environmentId, _ => new ApiHealthRecord
        {
            EnvironmentId   = environmentId,
            EnvironmentName = environmentName,
            SwaggerUrl      = swaggerUrl,
        });

        record.LastChecked    = DateTime.UtcNow;
        record.LastHttpStatus = statusCode;
        record.ResponseTimeMs = responseTimeMs;
        record.IsAvailable    = success;

        if (success)
        {
            record.LastSuccessfulCall   = DateTime.UtcNow;
            record.ConsecutiveFailures  = 0;
        }
        else
        {
            record.ConsecutiveFailures++;
        }
    }

    public int OnlineCount  => _records.Values.Count(r => r.IsAvailable);
    public int OfflineCount => _records.Values.Count(r => !r.IsAvailable);
}
