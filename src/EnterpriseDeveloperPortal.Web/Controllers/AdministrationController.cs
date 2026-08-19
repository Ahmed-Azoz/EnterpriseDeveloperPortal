using System.Diagnostics;
using EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.DeleteSetting;
using EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using EnterpriseDeveloperPortal.Application.Administration.Queries.GetAllSettings;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;
using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.CacheManagement.Interfaces;
using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;
using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Web.Services;
using EnterpriseDeveloperPortal.Web.ViewModels;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Handles all administration surfaces: system settings, feature flags, health,
/// logs, background jobs, cache, token configuration, and application config.
/// Restricted to users with the "Admin" role.
/// Accepts both the browser session Cookie (for page navigation) and a Bearer JWT
/// (for Ajax/API-style calls made by adminFetch() and automated/API clients).
/// </summary>
[Authorize(Policy = "AdminOnly", AuthenticationSchemes =
    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
    JwtBearerDefaults.AuthenticationScheme)]
public class AdministrationController : Controller
{
    private readonly IMediator                    _mediator;
    private readonly HealthCheckService           _healthCheckService;
    private readonly ISystemLogService            _logService;
    private readonly IBackgroundJobService        _jobService;
    private readonly ICacheManagementService      _cacheService;
    private readonly IOptions<JwtSettings>        _jwtOptions;
    private readonly IConfiguration               _configuration;
    private readonly IResourceDiscoveryService    _resourceDiscovery;
    private readonly IProjectEnvironmentRepository _environments;
    private readonly ApplicationDbContext         _db;
    private readonly ISwaggerReader               _swaggerReader;
    private readonly IConnectionHealthService     _connectionHealth;
    private readonly IApiHealthService            _apiHealth;
    private readonly INotificationService         _notifications;
    private readonly IProjectRepository           _projectRepo;
    private readonly ILogger<AdministrationController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public AdministrationController(
        IMediator                       mediator,
        HealthCheckService              healthCheckService,
        ISystemLogService               logService,
        IBackgroundJobService           jobService,
        ICacheManagementService         cacheService,
        IOptions<JwtSettings>           jwtOptions,
        IConfiguration                  configuration,
        IResourceDiscoveryService       resourceDiscovery,
        IProjectEnvironmentRepository   environments,
        ApplicationDbContext            db,
        ISwaggerReader                  swaggerReader,
        IConnectionHealthService        connectionHealth,
        IApiHealthService               apiHealth,
        INotificationService            notifications,
        IProjectRepository              projectRepo,
        ILogger<AdministrationController> logger)
    {
        _mediator           = mediator;
        _healthCheckService = healthCheckService;
        _logService         = logService;
        _jobService         = jobService;
        _cacheService       = cacheService;
        _jwtOptions         = jwtOptions;
        _configuration      = configuration;
        _resourceDiscovery  = resourceDiscovery;
        _environments       = environments;
        _db                 = db;
        _swaggerReader      = swaggerReader;
        _connectionHealth   = connectionHealth;
        _apiHealth          = apiHealth;
        _notifications      = notifications;
        _projectRepo        = projectRepo;
        _logger             = logger;
    }

    // ── Hub ────────────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Index()
    {
        ViewData["Title"]           = "Administration";
        ViewData["AdminActivePage"] = "Index";
        return View();
    }

    // ── System Settings ────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult SystemSettings()
    {
        ViewData["Title"]           = "System Settings";
        ViewData["AdminActivePage"] = "SystemSettings";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetSettingsData(CancellationToken ct)
    {
        var settings = await _mediator.Send(new GetAllSettingsQuery(), ct);
        var data = settings
            .Where(s => !s.Key.StartsWith("FeatureFlag:", StringComparison.OrdinalIgnoreCase))
            .Select(s => new { s.Id, s.Key, s.Value, Description = s.Description ?? string.Empty });
        return Json(new { data });
    }

    [HttpPost]
    public async Task<IActionResult> CreateSetting([FromBody] CreateSettingRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { error = "Invalid input." });

        var result = await _mediator.Send(
            new CreateSettingCommand(req.Key.Trim(), req.Value.Trim(), req.Description?.Trim()), ct);

        return result.Succeeded
            ? Json(new { success = true, data = result.Value })
            : BadRequest(new { error = string.Join("; ", result.Errors) });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateSetting([FromBody] UpdateSettingRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { error = "Invalid input." });

        var result = await _mediator.Send(
            new UpdateSettingCommand(req.Id, req.Key.Trim(), req.Value.Trim(), req.Description?.Trim()), ct);

        return result.Succeeded
            ? Json(new { success = true })
            : BadRequest(new { error = string.Join("; ", result.Errors) });
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteSetting(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new DeleteSettingCommand(id), ct);
        return result.Succeeded
            ? Json(new { success = true })
            : BadRequest(new { error = string.Join("; ", result.Errors) });
    }

    // ── Feature Flags ──────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult FeatureFlags()
    {
        ViewData["Title"]           = "Feature Flags";
        ViewData["AdminActivePage"] = "FeatureFlags";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetFeatureFlagsData(CancellationToken ct)
    {
        var settings = await _mediator.Send(new GetAllSettingsQuery(), ct);
        var data = settings
            .Where(s => s.Key.StartsWith("FeatureFlag:", StringComparison.OrdinalIgnoreCase))
            .Select(s => new
            {
                s.Id,
                Name        = s.Key["FeatureFlag:".Length..],
                Enabled     = string.Equals(s.Value, "true", StringComparison.OrdinalIgnoreCase),
                Description = s.Description ?? string.Empty
            });
        return Json(new { data });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleFeatureFlag([FromBody] ToggleFeatureFlagRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "Feature flag name is required." });

        var settings = await _mediator.Send(new GetAllSettingsQuery(), ct);
        var fullKey  = $"FeatureFlag:{req.Name.Trim()}";
        var existing = settings.FirstOrDefault(
            s => string.Equals(s.Key, fullKey, StringComparison.OrdinalIgnoreCase));

        var newValue = req.Enabled ? "true" : "false";

        if (existing is null)
        {
            var create = await _mediator.Send(
                new CreateSettingCommand(fullKey, newValue, req.Description), ct);
            return create.Succeeded
                ? Json(new { success = true })
                : BadRequest(new { error = string.Join("; ", create.Errors) });
        }

        var update = await _mediator.Send(
            new UpdateSettingCommand(existing.Id, existing.Key, newValue, existing.Description), ct);
        return update.Succeeded
            ? Json(new { success = true })
            : BadRequest(new { error = string.Join("; ", update.Errors) });
    }

    [HttpPost]
    public async Task<IActionResult> CreateFeatureFlag([FromBody] CreateSettingRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Key))
            return BadRequest(new { error = "Feature flag name is required." });

        var fullKey = $"FeatureFlag:{req.Key.Trim()}";
        var result  = await _mediator.Send(
            new CreateSettingCommand(fullKey, "false", req.Description?.Trim()), ct);
        return result.Succeeded
            ? Json(new { success = true, data = result.Value })
            : BadRequest(new { error = string.Join("; ", result.Errors) });
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteFeatureFlag(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new DeleteSettingCommand(id), ct);
        return result.Succeeded
            ? Json(new { success = true })
            : BadRequest(new { error = string.Join("; ", result.Errors) });
    }

    // ── Swagger Synchronization ────────────────────────────────────────────────
    [HttpGet]
    public IActionResult SwaggerSync()
    {
        ViewData["Title"]           = "Swagger Synchronization";
        ViewData["AdminActivePage"] = "SwaggerSync";
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ReadSwagger([FromBody] ReadSwaggerRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Url))
            return BadRequest(new { error = "Swagger URL is required." });

        var result = await _mediator.Send(new ReadSwaggerQuery(req.Url.Trim()), ct);
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        var ops = result.Value!.Operations.Select(o => new
        {
            o.Path,
            Method     = o.Method.ToUpperInvariant(),
            o.OperationId,
            Summary    = o.Summary ?? string.Empty,
            ParamCount = o.Parameters.Count
        });

        return Json(new { success = true, title = result.Value.Title, operations = ops });
    }

    // ── Project Settings ───────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> ProjectSettings(CancellationToken ct)
    {
        ViewData["Title"]           = "Project Settings";
        ViewData["AdminActivePage"] = "ProjectSettings";

        var projects   = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var catResult  = await _mediator.Send(new GetCategoriesQuery(), ct);
        var categories = catResult.Succeeded
            ? catResult.Value!
            : (IReadOnlyList<Application.Projects.Dtos.CategoryDto>)Array.Empty<Application.Projects.Dtos.CategoryDto>();

        var vm = new ProjectSettingsViewModel
        {
            Projects = projects.Select(p => new ProjectSettingRow
            {
                Id           = p.Id,
                Name         = p.Name,
                Description  = p.Description,
                CategoryName = categories.FirstOrDefault(c => c.Id == p.CategoryId)?.Name ?? "—"
            }).ToList()
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> GetProjectEnvironmentsData(Guid projectId, CancellationToken ct)
    {
        var dto = await _mediator.Send(
            new EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectDetails.GetProjectDetailsQuery(projectId), ct);
        if (dto is null) return NotFound();
        var data = dto.Environments.Select(e => new
        {
            e.Id,
            e.Name,
            EnvironmentType = e.EnvironmentType.ToString(),
            HasDbConnection  = e.DatabaseConnection?.HasPassword == true
                               || !string.IsNullOrEmpty(e.DatabaseConnection?.Server),
            HasApiConfig     = !string.IsNullOrEmpty(e.ApiConfiguration?.SwaggerUrl),
        });
        return Json(new { data });
    }

    // ── Token Configuration ────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult TokenConfig()
    {
        ViewData["Title"]           = "Token Configuration";
        ViewData["AdminActivePage"] = "TokenConfig";

        var jwt = _jwtOptions.Value;
        var vm  = new TokenConfigViewModel
        {
            Issuer        = jwt.Issuer,
            Audience      = jwt.Audience,
            ExpiryMinutes = jwt.ExpiryMinutes,
            SecretLength  = jwt.Secret?.Length ?? 0,
            SecretSource  = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("Jwt__Secret"))
                                ? "Environment Variable (Jwt__Secret)"
                                : "appsettings / Config File"
        };

        return View(vm);
    }

    // ── System Health ──────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult SystemHealth()
    {
        ViewData["Title"]           = "System Health";
        ViewData["AdminActivePage"] = "SystemHealth";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetHealthData(CancellationToken ct)
    {
        try
        {
            var report  = await _healthCheckService.CheckHealthAsync(ct);
            var entries = report.Entries.Select(kv => new
            {
                Name        = kv.Key,
                // Groups the dashboard into "Database" vs "Infrastructure" sections without
                // hardcoding check names — driven entirely by the tags assigned at registration.
                Type        = kv.Value.Tags.Contains("db") ? "Database" : "Infrastructure",
                Status      = kv.Value.Status.ToString(),
                // Surface a human-readable description but never the raw exception message.
                Description = kv.Value.Description
                              ?? (kv.Value.Exception is not null ? "Health check failed." : string.Empty),
                DurationMs  = (long)kv.Value.Duration.TotalMilliseconds,
                Tags        = kv.Value.Tags.ToArray()
            }).ToList();

            return Json(new
            {
                overall  = report.Status.ToString(),
                duration = (long)report.TotalDuration.TotalMilliseconds,
                checks   = entries.Count,
                entries
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check service threw an unexpected exception.");
            return Json(new
            {
                overall  = "Unhealthy",
                duration = 0L,
                checks   = 1,
                entries  = new[]
                {
                    new { Name = "error", Type = "Infrastructure", Status = "Unhealthy",
                          Description = "An unexpected error occurred while checking health.",
                          DurationMs  = 0L,
                          Tags        = Array.Empty<string>() }
                }
            });
        }
    }

    // ── System Logs ────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult SystemLogs()
    {
        ViewData["Title"]           = "System Logs";
        ViewData["AdminActivePage"] = "SystemLogs";
        ViewData["LogFiles"]        = _logService.GetAvailableLogFiles();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetLogsData(
        string? level = null, int max = 200, CancellationToken ct = default)
    {
        // Guard against unbounded log requests.
        const int MaxPageSize = 500;
        max = Math.Clamp(max, 1, MaxPageSize);

        var entries = await _logService.GetRecentLogsAsync(max, level, ct);
        var data = entries.Select(e => new
        {
            Timestamp    = e.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
            e.Level,
            e.Message,
            HasException = !string.IsNullOrWhiteSpace(e.Exception),
            e.Exception
        });
        return Json(new { data });
    }

    // ── Background Jobs ────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult BackgroundJobs()
    {
        ViewData["Title"]           = "Background Jobs";
        ViewData["AdminActivePage"] = "BackgroundJobs";
        return View(_jobService.GetAll());
    }

    [HttpPost]
    public async Task<IActionResult> TriggerJob(string id, CancellationToken ct)
    {
        var jobs = _jobService.GetAll();
        if (!jobs.Any(j => j.Id == id))
            return NotFound(new { error = $"Unknown job '{id}'." });

        _jobService.SetStatus(id, "Running");
        var sw = Stopwatch.StartNew();
        bool success;
        string resultMessage;

        try
        {
            switch (id)
            {
                case "run-health-checks":
                {
                    var report    = await _healthCheckService.CheckHealthAsync(ct);
                    resultMessage = $"Status: {report.Status} | {report.Entries.Count} check(s) | {(long)report.TotalDuration.TotalMilliseconds}ms";
                    success       = true;
                    break;
                }
                case "compact-cache":
                {
                    _cacheService.Compact(0.25);
                    resultMessage = "Compacted 25% of least-recently-used cache entries.";
                    success       = true;
                    break;
                }
                case "reload-settings":
                {
                    var settings  = await _mediator.Send(new GetAllSettingsQuery(), ct);
                    resultMessage = $"Loaded {settings.Count} setting(s) from the database.";
                    success       = true;
                    break;
                }
                case "audit-report":
                {
                    var since     = DateTime.UtcNow.AddDays(-30);
                    var audits    = await _mediator.Send(new GetAuditsQuery(From: since), ct);
                    resultMessage = $"{audits.Count} audit record(s) in the last 30 days.";
                    success       = true;
                    break;
                }

                // ── Sprint 4 automatic jobs (can also be triggered manually) ──
                case "refresh-swagger-cache":
                {
                    _swaggerReader.InvalidateAll();
                    int refreshed = 0;
                    var projects = await _projectRepo.GetAllDomainAsync(ct);
                    foreach (var proj in projects)
                    {
                        var envs = await _environments.GetByProjectIdAsync(proj.Id, ct);
                        foreach (var env in envs.Where(e => e.IsActive && e.ApiConfiguration?.SwaggerUrl != null))
                        {
                            await _swaggerReader.ReadAsync(env.ApiConfiguration!.SwaggerUrl!, ct);
                            refreshed++;
                        }
                    }
                    resultMessage = $"Invalidated cache and pre-fetched {refreshed} Swagger document(s).";
                    success       = true;
                    break;
                }
                case "sync-resources":
                {
                    var projects  = await _projectRepo.GetAllDomainAsync(ct);
                    int added = 0, updated = 0;
                    foreach (var proj in projects)
                    {
                        var results = await _resourceDiscovery.SyncProjectAsync(proj.Id, ct);
                        foreach (var r in results.Where(r => r.Success))
                        {
                            added   += r.Added;
                            updated += r.Updated;
                        }
                    }
                    resultMessage = $"Resource sync complete: +{added} added, ~{updated} updated.";
                    success       = true;
                    break;
                }
                case "connection-health-check":
                {
                    var online  = _connectionHealth.OnlineCount;
                    var offline = _connectionHealth.OfflineCount;
                    var warning = _connectionHealth.WarningCount;
                    resultMessage = $"Last known state — Online: {online}, Warning: {warning}, Offline: {offline}. Full probe runs automatically every few minutes.";
                    success       = true;
                    break;
                }
                case "api-health-check":
                {
                    var online  = _apiHealth.OnlineCount;
                    var offline = _apiHealth.OfflineCount;
                    resultMessage = $"Last known state — Online: {online}, Offline: {offline}. Full probe runs automatically every few minutes.";
                    success       = true;
                    break;
                }
                case "cache-cleanup":
                {
                    _cacheService.Compact(0.25);
                    resultMessage = "Compacted 25% of least-recently-used cache entries.";
                    success       = true;
                    break;
                }

                default:
                    return NotFound(new { error = $"Unknown job '{id}'." });
            }
        }
        catch (Exception ex)
        {
            success       = false;
            resultMessage = "The job encountered an unexpected error. See application logs for details.";
            _logger.LogError(ex, "Background job '{JobId}' failed.", id);
        }

        sw.Stop();
        _jobService.RecordExecution(id, success, sw.ElapsedMilliseconds, resultMessage);

        return Json(new { success, message = resultMessage, durationMs = sw.ElapsedMilliseconds });
    }

    // ── Cache Management ───────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult CacheManagement()
    {
        ViewData["Title"]           = "Cache Management";
        ViewData["AdminActivePage"] = "CacheManagement";
        return View(_cacheService.GetStats());
    }

    [HttpGet]
    public IActionResult GetCacheStats() => Json(_cacheService.GetStats());

    [HttpPost]
    public IActionResult ClearCache()
    {
        _cacheService.Clear();
        return Json(new { success = true, message = "Cache cleared successfully.", clearedAt = DateTime.UtcNow });
    }

    // ── Application Configuration ──────────────────────────────────────────────
    [HttpGet]
    public IActionResult AppConfig()
    {
        ViewData["Title"]           = "Application Configuration";
        ViewData["AdminActivePage"] = "AppConfig";
        return View(BuildConfigTree());
    }

    // ── Helpers ────────────────────────────────────────────────────────────────
    private List<ConfigSectionViewModel> BuildConfigTree()
    {
        static bool IsSensitive(string key)
        {
            var k = key.ToLowerInvariant();
            return k.Contains("password")  || k.Contains("secret") ||
                   k.Contains("connectionstring") || k.Contains("apikey") ||
                   (k.Contains("token") && k.Contains("secret")) ||
                   k.EndsWith("_key") || k.EndsWith(".key");
        }

        var sections = new Dictionary<string, ConfigSectionViewModel>(StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in _configuration.AsEnumerable()
                     .Where(kv => kv.Value is not null)
                     .OrderBy(kv => kv.Key))
        {
            var parts   = key.Split(':');
            var section = parts[0];

            if (!sections.TryGetValue(section, out var sec))
            {
                sec = new ConfigSectionViewModel { Name = section };
                sections[section] = sec;
            }

            var displayKey = parts.Length > 1 ? string.Join(":", parts[1..]) : key;
            sec.Entries.Add(new ConfigEntryViewModel
            {
                Key       = displayKey,
                Value     = IsSensitive(key) ? "***masked***" : (value ?? "(null)"),
                Sensitive = IsSensitive(key)
            });
        }

        return sections.Values.OrderBy(s => s.Name).ToList();
    }

    // ── Resources ──────────────────────────────────────────────────────────────

    /// <summary>Renders the resource catalogue admin page.</summary>
    [HttpGet]
    public async Task<IActionResult> Resources(CancellationToken ct)
    {
        ViewData["Title"]           = "Resources";
        ViewData["AdminActivePage"] = "Resources";

        var projects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        return View(projects);
    }

    /// <summary>
    /// Returns paginated resource records, optionally filtered by project, source, or status.
    /// Uses <c>IgnoreQueryFilters()</c> so that inactive resources are visible to administrators.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetResourcesData(
        Guid?   projectId   = null,
        string? source      = null,
        bool?   isActive    = null,
        string? search      = null,
        CancellationToken ct = default)
    {
        var query = _db.Resources
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
            query = query.Where(r => r.ProjectId == projectId);
        if (!string.IsNullOrWhiteSpace(source))
            query = query.Where(r => r.Source == source);
        if (isActive.HasValue)
            query = query.Where(r => r.IsActive == isActive);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => r.ResourceName.Contains(search));

        var records = await query
            .OrderByDescending(r => r.LastSyncedAt)
            .ThenBy(r => r.ResourceName)
            .Take(500)
            .Select(r => new
            {
                id           = r.Id,
                projectId    = r.ProjectId,
                environmentId = r.EnvironmentId,
                resourceType = r.ResourceType,
                resourceName = r.ResourceName,
                description  = r.Description,
                source       = r.Source,
                isActive     = r.IsActive,
                lastSyncedAt = r.LastSyncedAt,
            })
            .ToListAsync(ct);

        return Json(records);
    }

    /// <summary>
    /// Triggers a full resource sync for all environments within the given project.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> SyncProject(Guid projectId, CancellationToken ct)
    {
        if (projectId == Guid.Empty)
            return BadRequest(new { error = "projectId is required." });

        _logger.LogInformation("Administration: manual resource sync triggered for project {Id}.", projectId);

        var results = await _resourceDiscovery.SyncProjectAsync(projectId, ct);

        return Json(new
        {
            success = true,
            results = results.Select(r => new
            {
                environmentId   = r.EnvironmentId,
                environmentName = r.EnvironmentName,
                source          = r.Source,
                added           = r.Added,
                updated         = r.Updated,
                deactivated     = r.Deactivated,
                success         = r.Success,
                error           = r.Error,
                syncedAt        = r.SyncedAt,
            }),
        });
    }

    /// <summary>
    /// Triggers a resource sync for a single environment.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> SyncEnvironment(Guid environmentId, CancellationToken ct)
    {
        if (environmentId == Guid.Empty)
            return BadRequest(new { error = "environmentId is required." });

        _logger.LogInformation("Administration: manual resource sync triggered for environment {Id}.", environmentId);

        var results = await _resourceDiscovery.SyncEnvironmentAsync(environmentId, ct);

        return Json(new
        {
            success = true,
            results = results.Select(r => new
            {
                environmentId   = r.EnvironmentId,
                environmentName = r.EnvironmentName,
                source          = r.Source,
                added           = r.Added,
                updated         = r.Updated,
                deactivated     = r.Deactivated,
                success         = r.Success,
                error           = r.Error,
                syncedAt        = r.SyncedAt,
            }),
        });
    }
}
