using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.CacheManagement.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using EnterpriseDeveloperPortal.Application.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;

/// <summary>
/// Periodically compacts the in-memory cache by evicting the least-recently-used 25%
/// of entries to prevent unbounded memory growth.
/// </summary>
public sealed class CacheCleanupHostedService : PeriodicHostedServiceBase
{
    private readonly IOptions<PortalSettings> _settings;

    public CacheCleanupHostedService(
        IServiceScopeFactory             scopeFactory,
        IBackgroundJobService            jobService,
        INotificationService             notifications,
        IOptions<PortalSettings>         settings,
        ILogger<CacheCleanupHostedService> logger)
        : base(scopeFactory, jobService, notifications, logger)
    {
        _settings = settings;
    }

    protected override string   JobId    => "cache-cleanup";
    protected override TimeSpan Interval => TimeSpan.FromMinutes(
        _settings.Value.BackgroundJobs.CacheCleanupIntervalMinutes);

    protected override Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
    {
        var cache = scope.ServiceProvider.GetRequiredService<ICacheManagementService>();
        cache.Compact(0.25);
        Logger.LogInformation("CacheCleanup: compacted 25% of LRU cache entries.");
        return Task.CompletedTask;
    }
}
