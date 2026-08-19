using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Base class for periodic background services.
/// Each execution is scoped (creates a new DI scope) so scoped services are
/// safely resolved inside <see cref="ExecuteIterationAsync"/>.
/// </summary>
public abstract class PeriodicHostedServiceBase : BackgroundService
{
    protected readonly IServiceScopeFactory  ScopeFactory;
    protected readonly IBackgroundJobService JobService;
    protected readonly INotificationService  Notifications;
    protected readonly ILogger               Logger;

    protected PeriodicHostedServiceBase(
        IServiceScopeFactory  scopeFactory,
        IBackgroundJobService jobService,
        INotificationService  notifications,
        ILogger               logger)
    {
        ScopeFactory  = scopeFactory;
        JobService    = jobService;
        Notifications = notifications;
        Logger        = logger;
    }

    /// <summary>Unique job ID used to record execution in <see cref="IBackgroundJobService"/>.</summary>
    protected abstract string JobId { get; }

    /// <summary>Interval between executions. Read from <c>PortalSettings</c> in each subclass.</summary>
    protected abstract TimeSpan Interval { get; }

    /// <summary>Executes one iteration of work. A new DI scope is provided.</summary>
    protected abstract Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct);

    /// <summary>
    /// Brief initial delay so the host finishes building before the first run.
    /// Exposed as virtual solely so tests can shorten it without changing production behavior.
    /// </summary>
    protected virtual TimeSpan InitialDelay => TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(InitialDelay, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            JobService.SetStatus(JobId, "Running");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await using var scope = ScopeFactory.CreateAsyncScope();
                await ExecuteIterationAsync(scope, stoppingToken);
                sw.Stop();
                JobService.RecordExecution(JobId, true, sw.ElapsedMilliseconds,
                    $"Completed at {DateTime.UtcNow:HH:mm:ss} UTC ({sw.ElapsedMilliseconds}ms).");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Logger.LogError(ex, "Background job '{JobId}' encountered an error.", JobId);
                JobService.RecordExecution(JobId, false, sw.ElapsedMilliseconds,
                    $"Failed: {ex.Message}");
                Notifications.Push(
                    NotificationType.BackgroundJobFailure,
                    $"Job '{JobId}' failed",
                    ex.Message,
                    NotificationSeverity.Error);
            }
            finally
            {
                JobService.SetStatus(JobId, "Idle");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
