using System.Diagnostics;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Generic;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Periodically probes each environment's database connection and records
/// results in <see cref="IConnectionHealthService"/>.
/// </summary>
public sealed class ConnectionHealthHostedService : PeriodicHostedServiceBase
{
    private readonly IOptions<PortalSettings>      _settings;
    private readonly IConnectionHealthService      _health;

    public ConnectionHealthHostedService(
        IServiceScopeFactory                   scopeFactory,
        IBackgroundJobService                  jobService,
        INotificationService                   notifications,
        IOptions<PortalSettings>               settings,
        IConnectionHealthService               health,
        ILogger<ConnectionHealthHostedService> logger)
        : base(scopeFactory, jobService, notifications, logger)
    {
        _settings = settings;
        _health   = health;
    }

    protected override string   JobId    => "connection-health-check";
    protected override TimeSpan Interval => TimeSpan.FromMinutes(
        _settings.Value.BackgroundJobs.ConnectionHealthIntervalMinutes);

    protected override async Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
    {
        var envRepo = scope.ServiceProvider.GetRequiredService<IProjectEnvironmentRepository>();
        var factory = scope.ServiceProvider.GetRequiredService<IDatabaseConnectionFactory>();
        var projectRepo = scope.ServiceProvider.GetRequiredService<IProjectRepository>();

        var projects = await projectRepo.GetAllDomainAsync(ct);
        var historyRepo = scope.ServiceProvider.GetRequiredService<IConnectionHealthHistoryRepository>();
        var historyBatch = new List<ConnectionHealthHistoryEntry>();
        int online = 0, offline = 0;

        foreach (var project in projects)
        {
            var envs = await envRepo.GetByProjectIdAsync(project.Id, ct);
            foreach (var env in envs.Where(e => e.IsActive && e.DatabaseConnection?.Server != null))
            {
                var sw = Stopwatch.StartNew();
                bool success = false;
                string? errorMsg = null;

                try
                {
                    await using var conn = await factory.CreateAsync(env.Id, ct);
                    if (conn is null)
                    {
                        errorMsg = "No connection configured.";
                        _health.Record(env.Id, env.Name, false, sw.ElapsedMilliseconds, errorMsg);
                        offline++;
                    }
                    else
                    {
                        await conn.OpenAsync(ct);
                        sw.Stop();
                        success = true;
                        _health.Record(env.Id, env.Name, true, sw.ElapsedMilliseconds);
                        online++;
                    }
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    errorMsg = ex.Message;
                    _health.Record(env.Id, env.Name, false, sw.ElapsedMilliseconds, errorMsg);
                    offline++;
                    Notifications.Push(
                        NotificationType.ConnectionFailure,
                        $"Connection failed: {env.Name}",
                        ex.Message,
                        NotificationSeverity.Error);
                }

                // Persist this probe to history
                var snapshot = _health.Get(env.Id);
                historyBatch.Add(new ConnectionHealthHistoryEntry
                {
                    EnvironmentId   = env.Id,
                    EnvironmentName = env.Name,
                    ProjectId       = env.ProjectId,
                    Timestamp       = DateTime.UtcNow,
                    Status          = snapshot?.Status.ToString() ?? (success ? "Online" : "Offline"),
                    ResponseTimeMs  = sw.ElapsedMilliseconds,
                    ErrorMessage    = errorMsg,
                    FailureCount    = snapshot?.FailureCount ?? 0,
                });
            }
        }

        foreach (var entry in historyBatch)
            await historyRepo.AddAsync(entry, ct);
        await historyRepo.SaveChangesAsync(ct);

        Logger.LogInformation("ConnectionHealth: {Online} online, {Offline} offline.", online, offline);
    }
}
