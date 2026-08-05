namespace EnterpriseDeveloperPortal.Application.Common.Settings;

/// <summary>
/// Strongly-typed configuration options for the Enterprise Developer Portal.
/// Bound from <c>appsettings.json</c> at startup.
/// </summary>
public sealed class PortalSettings
{
    public const string SectionName = "Portal";

    public SwaggerCacheSettings    SwaggerCache    { get; set; } = new();
    public BackgroundJobSettings   BackgroundJobs  { get; set; } = new();
    public int                     AuditRetentionDays { get; set; } = 90;
    public int                     DefaultTimeoutSeconds { get; set; } = 30;
    public HealthCheckSettings     HealthChecks    { get; set; } = new();
}

public sealed class SwaggerCacheSettings
{
    /// <summary>How long a cached Swagger document remains valid. Default: 10 minutes.</summary>
    public int TtlMinutes { get; set; } = 10;
}

public sealed class BackgroundJobSettings
{
    /// <summary>How often the Swagger cache is refreshed for all configured environments. Default: 60 minutes.</summary>
    public int SwaggerRefreshIntervalMinutes   { get; set; } = 60;

    /// <summary>How often resource discovery runs for all projects. Default: 120 minutes.</summary>
    public int ResourceSyncIntervalMinutes     { get; set; } = 120;

    /// <summary>How often DB connection health is checked. Default: 5 minutes.</summary>
    public int ConnectionHealthIntervalMinutes { get; set; } = 5;

    /// <summary>How often API health is checked. Default: 10 minutes.</summary>
    public int ApiHealthIntervalMinutes        { get; set; } = 10;

    /// <summary>How often the memory cache is compacted. Default: 30 minutes.</summary>
    public int CacheCleanupIntervalMinutes     { get; set; } = 30;
}

public sealed class HealthCheckSettings
{
    public int TimeoutSeconds { get; set; } = 10;
    public int WarningThresholdFailures { get; set; } = 2;
    public int OfflineThresholdFailures { get; set; } = 5;
}
