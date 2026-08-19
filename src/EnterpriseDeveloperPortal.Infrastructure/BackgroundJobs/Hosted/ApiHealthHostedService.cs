using System.Diagnostics;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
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
        var historyBatch = new List<ApiHealthHistoryEntry>();
        int online = 0, offline = 0;

        foreach (var project in projects)
        {
            var envs = await envRepo.GetByProjectIdAsync(project.Id, ct);
            foreach (var env in envs.Where(e => e.IsActive && !string.IsNullOrEmpty(e.ApiConfiguration?.SwaggerUrl)))
            {
                var swaggerUrl = env.ApiConfiguration!.SwaggerUrl!;
                var sw = Stopwatch.StartNew();
                int? statusCode = null;
                string? errorMessage = null;
                bool success;

                try
                {
                    var resp = await http.GetAsync(swaggerUrl, ct);
                    sw.Stop();
                    success = resp.IsSuccessStatusCode;
                    statusCode = (int)resp.StatusCode;
                    _health.Record(env.Id, env.Name, swaggerUrl, statusCode.Value, sw.ElapsedMilliseconds, success);

                    if (success) online++; else offline++;

                    if (!success)
                    {
                        errorMessage = $"HTTP {statusCode} {resp.ReasonPhrase}".Trim();
                        Notifications.Push(
                            NotificationType.ApiFailure,
                            $"API unhealthy: {env.Name}",
                            $"Swagger returned {statusCode}",
                            NotificationSeverity.Warning);
                    }
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    success = false;
                    errorMessage = SummarizeError(ex);
                    _health.Record(env.Id, env.Name, swaggerUrl, 0, sw.ElapsedMilliseconds, false);
                    offline++;
                    Notifications.Push(
                        NotificationType.ApiFailure,
                        $"API unreachable: {env.Name}",
                        errorMessage,
                        NotificationSeverity.Error);
                }

                var snapshot = _health.Get(env.Id);
                historyBatch.Add(new ApiHealthHistoryEntry
                {
                    EnvironmentId       = env.Id,
                    EnvironmentName     = env.Name,
                    CheckedAt           = DateTime.UtcNow,
                    IsAvailable         = success,
                    ResponseTimeMs      = sw.ElapsedMilliseconds,
                    HttpStatusCode      = statusCode,
                    ConsecutiveFailures = snapshot?.ConsecutiveFailures ?? 0,
                    ErrorMessage        = success ? null : errorMessage,
                });
            }
        }

        // History persistence is best-effort: a failure here must never fail the
        // health probe itself or crash the hosted service (mirrors ConnectionHealthHostedService).
        try
        {
            var historyRepo = scope.ServiceProvider.GetRequiredService<IApiHealthHistoryRepository>();
            foreach (var entry in historyBatch)
                await historyRepo.AddAsync(entry, ct);
            await historyRepo.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "ApiHealth: failed to persist history (in-memory state remains valid).");
        }

        Logger.LogInformation("ApiHealth: {Online} online, {Offline} offline.", online, offline);
    }

    /// <summary>
    /// Produces a safe diagnostic summary for an exception without leaking secrets,
    /// headers, tokens, or connection details.
    /// </summary>
    private static string SummarizeError(Exception ex) => ex switch
    {
        TaskCanceledException => "Request timed out",
        HttpRequestException hre when hre.InnerException is System.Net.Sockets.SocketException => "Connection refused",
        HttpRequestException => "HTTP request failed",
        _ => ex.GetType().Name,
    };
}
