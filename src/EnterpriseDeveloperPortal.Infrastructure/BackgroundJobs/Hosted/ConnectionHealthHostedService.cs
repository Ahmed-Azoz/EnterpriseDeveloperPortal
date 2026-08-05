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
        int online = 0, offline = 0;

        foreach (var project in projects)
        {
            var envs = await envRepo.GetByProjectIdAsync(project.Id, ct);
            foreach (var env in envs.Where(e => e.IsActive && e.DatabaseConnection?.Server != null))
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    await using var conn = await factory.CreateAsync(env.Id, ct);
                    if (conn is null)
                    {
                        _health.Record(env.Id, env.Name, false, sw.ElapsedMilliseconds, "No connection configured.");
                        offline++;
                        continue;
                    }
                    await conn.OpenAsync(ct);
                    sw.Stop();
                    _health.Record(env.Id, env.Name, true, sw.ElapsedMilliseconds);
                    online++;
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    _health.Record(env.Id, env.Name, false, sw.ElapsedMilliseconds, ex.Message);
                    offline++;

                    Notifications.Push(
                        NotificationType.ConnectionFailure,
                        $"Connection failed: {env.Name}",
                        ex.Message,
                        NotificationSeverity.Error);
                }
            }
        }

        Logger.LogInformation("ConnectionHealth: {Online} online, {Offline} offline.", online, offline);
    }
}
