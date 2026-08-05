using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Periodically discovers and synchronizes database tables, views, and API endpoints
/// for all projects into <c>cfg.Resources</c>.
/// </summary>
public sealed class ResourceSyncHostedService : PeriodicHostedServiceBase
{
    private readonly IOptions<PortalSettings> _settings;

    public ResourceSyncHostedService(
        IServiceScopeFactory           scopeFactory,
        IBackgroundJobService          jobService,
        INotificationService           notifications,
        IOptions<PortalSettings>       settings,
        ILogger<ResourceSyncHostedService> logger)
        : base(scopeFactory, jobService, notifications, logger)
    {
        _settings = settings;
    }

    protected override string   JobId    => "sync-resources";
    protected override TimeSpan Interval => TimeSpan.FromMinutes(
        _settings.Value.BackgroundJobs.ResourceSyncIntervalMinutes);

    protected override async Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
    {
        var projectRepo   = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        var discoveryService = scope.ServiceProvider.GetRequiredService<IResourceDiscoveryService>();

        var projects = await projectRepo.GetAllDomainAsync(ct);
        int added = 0, updated = 0, failed = 0;

        foreach (var project in projects)
        {
            var results = await discoveryService.SyncProjectAsync(project.Id, ct);
            foreach (var r in results)
            {
                if (r.Success) { added += r.Added; updated += r.Updated; }
                else
                {
                    failed++;
                    Notifications.Push(
                        NotificationType.SwaggerSyncFailure,
                        $"Resource sync failed for {r.EnvironmentName}",
                        r.Error ?? "Unknown error",
                        NotificationSeverity.Warning);
                }
            }
        }

        Logger.LogInformation("ResourceSync: +{Added} ~{Updated} (failures={Failed}).", added, updated, failed);
    }
}
