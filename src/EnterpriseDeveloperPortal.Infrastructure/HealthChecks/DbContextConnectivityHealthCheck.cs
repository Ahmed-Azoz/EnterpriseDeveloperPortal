using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EnterpriseDeveloperPortal.Infrastructure.HealthChecks;

/// <summary>
/// Performs a real, bounded connectivity check against a specific <see cref="DbContext"/>.
/// Uses <see cref="DbContext.Database"/>'s <c>CanConnectAsync</c> so the check exercises an
/// actual round-trip to the database rather than just resolving the DI container.
/// Never logs or surfaces the connection string, credentials, or raw exception details —
/// callers only ever see a generic, safe description.
/// </summary>
public sealed class DbContextConnectivityHealthCheck<TContext> : IHealthCheck
    where TContext : DbContext
{
    private readonly TContext _dbContext;
    private readonly TimeSpan _timeout;

    public DbContextConnectivityHealthCheck(TContext dbContext, TimeSpan timeout)
    {
        _dbContext = dbContext;
        _timeout   = timeout;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_timeout);

        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(timeoutCts.Token);
            return canConnect
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Unable to connect to the database.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timed out on our own bound, not because the caller cancelled the request.
            return HealthCheckResult.Unhealthy("Connection timeout.");
        }
        catch (Exception)
        {
            // Never surface the raw exception message — it may contain server names,
            // instance details, or other connection metadata.
            return HealthCheckResult.Unhealthy("Connection failed.");
        }
    }
}
