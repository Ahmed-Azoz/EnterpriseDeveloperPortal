using System.Diagnostics;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Periodically probes the Swagger URL of each API-configured environment to
/// assess availability, and records results in <see cref="IApiHealthService"/>.
/// </summary>
public sealed class ApiHealthHostedService : PeriodicHostedServiceBase
{
    private readonly IOptions<PortalSettings> _settings;
    private readonly IApiHealthService        _health;
    private readonly IHttpClientFactory       _httpFactory;

    public ApiHealthHostedService(
        IServiceScopeFactory             scopeFactory,
        IBackgroundJobService            jobService,
        INotificationService             notifications,
        IOptions<PortalSettings>         settings,
        IApiHealthService                health,
        IHttpClientFactory               httpFactory,
        ILogger<ApiHealthHostedService>  logger)
        : base(scopeFactory, jobService, notifications, logger)
    {
        _settings    = settings;
        _health      = health;
        _httpFactory = httpFactory;
    }

    protected override string   JobId    => "api-health-check";
    protected override TimeSpan Interval => TimeSpan.FromMinutes(
        _settings.Value.BackgroundJobs.ApiHealthIntervalMinutes);

    protected override async Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
    {
        var envRepo     = scope.ServiceProvider.GetRequiredService<IProjectEnvironmentRepository>();
        var projectRepo = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        var http        = _httpFactory.CreateClient("ApiHealthProbe");
        http.Timeout    = TimeSpan.FromSeconds(_settings.Value.HealthChecks.TimeoutSeconds);

        var projects = await projectRepo.GetAllDomainAsync(ct);
        int online = 0, offline = 0;

        foreach (var project in projects)
        {
            var envs = await envRepo.GetByProjectIdAsync(project.Id, ct);
            foreach (var env in envs.Where(e => e.IsActive && !string.IsNullOrEmpty(e.ApiConfiguration?.SwaggerUrl)))
            {
                var swaggerUrl = env.ApiConfiguration!.SwaggerUrl!;
                var sw = Stopwatch.StartNew();
                try
                {
                    var resp = await http.GetAsync(swaggerUrl, ct);
                    sw.Stop();
                    bool success = resp.IsSuccessStatusCode;
                    _health.Record(env.Id, env.Name, swaggerUrl, (int)resp.StatusCode, sw.ElapsedMilliseconds, success);

                    if (success) online++; else offline++;

                    if (!success)
                        Notifications.Push(
                            NotificationType.ApiFailure,
                            $"API unhealthy: {env.Name}",
                            $"Swagger returned {(int)resp.StatusCode}",
                            NotificationSeverity.Warning);
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    _health.Record(env.Id, env.Name, swaggerUrl, 0, sw.ElapsedMilliseconds, false);
                    offline++;
                    Notifications.Push(
                        NotificationType.ApiFailure,
                        $"API unreachable: {env.Name}",
                        ex.Message,
                        NotificationSeverity.Error);
                }
            }
        }

        Logger.LogInformation("ApiHealth: {Online} online, {Offline} offline.", online, offline);
    }
}
