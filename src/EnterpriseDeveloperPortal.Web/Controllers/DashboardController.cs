using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Web.Authorization;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Serves the main application dashboard with real metrics across projects,
/// resources, connections, API health, and recent activity.
/// </summary>
[Authorize]
public class DashboardController : Controller
{
    private readonly IMediator                         _mediator;
    private readonly ApplicationDbContext              _db;
    private readonly IAuditRepository                  _auditRepo;
    private readonly IConnectionHealthService          _connectionHealth;
    private readonly IApiHealthService                 _apiHealth;
    private readonly UserManager<IdentityUser>         _userManager;
    private readonly IAuthorizedProjectsService        _authorizedProjects;
    private readonly ICurrentUserService               _currentUser;
    private readonly ILogger<DashboardController>      _logger;

    public DashboardController(
        IMediator                    mediator,
        ApplicationDbContext         db,
        IAuditRepository             auditRepo,
        IConnectionHealthService     connectionHealth,
        IApiHealthService            apiHealth,
        UserManager<IdentityUser>    userManager,
        IAuthorizedProjectsService   authorizedProjects,
        ICurrentUserService          currentUser,
        ILogger<DashboardController> logger)
    {
        _mediator           = mediator;
        _db                 = db;
        _auditRepo          = auditRepo;
        _connectionHealth   = connectionHealth;
        _apiHealth          = apiHealth;
        _userManager        = userManager;
        _authorizedProjects = authorizedProjects;
        _currentUser        = currentUser;
        _logger             = logger;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var vm      = new DashboardViewModel();
        var isAdmin = User.IsAdmin();

        HashSet<Guid>? authorizedProjectIds = null;
        if (!isAdmin)
        {
            var userId = _currentUser.UserId;
            authorizedProjectIds = userId.HasValue
                ? new HashSet<Guid>(await _authorizedProjects.GetAuthorizedProjectIdsAsync(userId.Value, ct))
                : new HashSet<Guid>();
        }

        // ── Projects ──────────────────────────────────────────────────────────
        var allProjects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var projects = isAdmin
            ? allProjects
            : allProjects.Where(p => authorizedProjectIds!.Contains(p.Id)).ToList();
        vm.NumberOfProjects = projects.Count;
        vm.RecentProjects   = projects.Take(6)
            .Select(p => new ProjectSummaryViewModel { Id = p.Id, Name = p.Name, Description = p.Description })
            .ToList();

        // ── Resource counts (direct DB queries, no extra round-trips) ─────────
        var resourcesQuery = _db.Resources.AsNoTracking().Where(r => r.IsActive);
        if (!isAdmin)
        {
            resourcesQuery = resourcesQuery.Where(r => r.ProjectId.HasValue && authorizedProjectIds!.Contains(r.ProjectId.Value));
        }

        vm.NumberOfTables    = await resourcesQuery.CountAsync(r => r.ResourceType == (int)ResourceType.Table, ct);
        vm.NumberOfApis      = await resourcesQuery.CountAsync(r => r.ResourceType == (int)ResourceType.API, ct);
        vm.NumberOfResources = await resourcesQuery.CountAsync(ct);

        if (isAdmin)
        {
            vm.NumberOfDatabaseConnections = await _db.ProjectDatabaseConnections.AsNoTracking()
                .CountAsync(ct);

            vm.NumberOfApiConnections = await _db.ProjectApiConfigurations.AsNoTracking()
                .CountAsync(a => a.SwaggerUrl != null, ct);
        }
        else
        {
            vm.NumberOfDatabaseConnections = await _db.ProjectDatabaseConnections.AsNoTracking()
                .Join(_db.ProjectEnvironments.AsNoTracking(), c => c.EnvironmentId, e => e.Id, (c, e) => e.ProjectId)
                .CountAsync(pid => authorizedProjectIds!.Contains(pid), ct);

            vm.NumberOfApiConnections = await _db.ProjectApiConfigurations.AsNoTracking()
                .Where(a => a.SwaggerUrl != null)
                .Join(_db.ProjectEnvironments.AsNoTracking(), c => c.EnvironmentId, e => e.Id, (c, e) => e.ProjectId)
                .CountAsync(pid => authorizedProjectIds!.Contains(pid), ct);
        }

        // ── Users ─────────────────────────────────────────────────────────────
        // ── Users ────────────────────────────────────────────────────────────────
        if (isAdmin)
        {
            try { vm.NumberOfUsers = await _userManager.Users.CountAsync(ct); }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Dashboard: could not count users.");
                vm.NumberOfUsers = 0;
            }
        }
        else
        {
            vm.NumberOfUsers = 1;
        }

        // ── Connection + API health ───────────────────────────────────────────
        vm.ConnectionHealthItems = _connectionHealth.GetAll();
        vm.ApiHealthItems        = _apiHealth.GetAll();
        vm.OnlineConnections     = _connectionHealth.OnlineCount;
        vm.OfflineConnections    = _connectionHealth.OfflineCount;
        vm.WarningConnections    = _connectionHealth.WarningCount;

        // ── Recent activity ───────────────────────────────────────────────────
        var since   = DateTime.UtcNow.AddDays(-7);
        var audits  = await _auditRepo.QueryAsync(from: since, cancellationToken: ct);

        vm.RecentActivities = audits.Take(10)
            .Select(MapAudit).ToList();

        vm.RecentSqlActivity = audits
            .Where(a => a.EventType == AuditEventType.Select)
            .Take(5).Select(MapAudit).ToList();

        vm.RecentApiActivity = audits
            .Where(a => a.EventType == AuditEventType.ApiCall)
            .Take(5).Select(MapAudit).ToList();

        // ── Top projects (last 30 days) ────────────────────────────────────────
        var recent30 = await _auditRepo.QueryAsync(from: DateTime.UtcNow.AddDays(-30), cancellationToken: ct);
        vm.TopProjects = recent30
            .Where(a => a.ProjectId.HasValue)
            .GroupBy(a => a.ProjectId!.Value)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => new TopProjectViewModel { ProjectId = g.Key, ActivityCount = g.Count() })
            .ToList();

        vm.TopUsers = recent30
            .Where(a => a.UserName != null)
            .GroupBy(a => a.UserName!)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => new TopUserViewModel { UserName = g.Key, ActivityCount = g.Count() })
            .ToList();

        // ── System status ─────────────────────────────────────────────────────
        vm.SystemStatus = BuildSystemStatus();

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Metrics(CancellationToken ct)
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery(), ct);
        var tables   = await _db.Resources.AsNoTracking().CountAsync(r => r.IsActive && r.ResourceType == (int)ResourceType.Table, ct);
        var apis     = await _db.Resources.AsNoTracking().CountAsync(r => r.IsActive && r.ResourceType == (int)ResourceType.API, ct);
        int users    = 0;
        try { users = await _userManager.Users.CountAsync(ct); } catch { }

        return Ok(new
        {
            projects = projects.Count,
            tables,
            apis,
            users,
            onlineConnections  = _connectionHealth.OnlineCount,
            offlineConnections = _connectionHealth.OfflineCount,
            apiOnline          = _apiHealth.OnlineCount,
            apiOffline         = _apiHealth.OfflineCount,
        });
    }

    private static AuditViewModel MapAudit(AuditRecord a) => new()
    {
        Timestamp    = a.Timestamp,
        EventType    = a.EventType.ToString(),
        UserName     = a.UserName,
        Action       = a.Action,
        ResourceType = a.ResourceType,
    };

    private static SystemStatusViewModel BuildSystemStatus()
    {
        var proc   = Process.GetCurrentProcess();
        var gcInfo = GC.GetGCMemoryInfo();
        var memPct = gcInfo.TotalAvailableMemoryBytes > 0
            ? (int)(proc.WorkingSet64 * 100L / gcInfo.TotalAvailableMemoryBytes)
            : 0;
        return new SystemStatusViewModel
        {
            Cpu           = 0,  // CPU% requires async sampling; deferred
            Memory        = Math.Min(memPct, 100),
            UptimeMinutes = (int)(DateTime.UtcNow - proc.StartTime.ToUniversalTime()).TotalMinutes,
        };
    }
}
