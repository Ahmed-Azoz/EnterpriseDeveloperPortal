using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Periodically refreshes Swagger document cache for every configured environment.
/// Prevents documents from going stale without requiring user interaction.
/// </summary>
public sealed class SwaggerCacheRefreshHostedService : PeriodicHostedServiceBase
{
    private readonly IOptions<PortalSettings> _settings;

    public SwaggerCacheRefreshHostedService(
        IServiceScopeFactory              scopeFactory,
        IBackgroundJobService             jobService,
        INotificationService              notifications,
        IOptions<PortalSettings>          settings,
        ILogger<SwaggerCacheRefreshHostedService> logger)
        : base(scopeFactory, jobService, notifications, logger)
    {
        _settings = settings;
    }

    protected override string    JobId    => "refresh-swagger-cache";
    protected override TimeSpan  Interval => TimeSpan.FromMinutes(
        _settings.Value.BackgroundJobs.SwaggerRefreshIntervalMinutes);

    protected override async Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
    {
        var envRepo = scope.ServiceProvider.GetRequiredService<IProjectEnvironmentRepository>();
        var reader  = scope.ServiceProvider.GetRequiredService<ISwaggerReader>();

        // Invalidate all stale entries first, then re-fetch
        reader.InvalidateAll();

        var projects = await scope.ServiceProvider
            .GetRequiredService<Application.Projects.Interfaces.IProjectRepository>()
            .GetAllDomainAsync(ct);

        int refreshed = 0;
        foreach (var project in projects)
        {
            var envs = await envRepo.GetByProjectIdAsync(project.Id, ct);
            foreach (var env in envs.Where(e => e.IsActive && !string.IsNullOrEmpty(e.ApiConfiguration?.SwaggerUrl)))
            {
                await reader.ReadAsync(env.ApiConfiguration!.SwaggerUrl!, ct);
                refreshed++;
            }
        }

        Logger.LogInformation("SwaggerCacheRefresh: refreshed {Count} Swagger document(s).", refreshed);
    }
}
