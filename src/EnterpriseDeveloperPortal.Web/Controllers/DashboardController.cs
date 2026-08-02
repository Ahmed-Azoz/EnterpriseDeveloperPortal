using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Serves the main application dashboard and its supporting JSON metrics endpoint.
/// </summary>
[Authorize]
public class DashboardController : Controller
{
    private readonly IMediator                    _mediator;
    private readonly ILogger<DashboardController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public DashboardController(IMediator mediator, ILogger<DashboardController> logger)
    {
        _mediator = mediator;
        _logger   = logger;
    }

    /// <summary>Renders the dashboard index page.</summary>
    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel();

        var projects = await _mediator.Send(new GetAllProjectsQuery());
        vm.NumberOfProjects = projects.Count;

        // NumberOfApis: no cross-project integration count query exists yet.
        vm.NumberOfApis = 0;

        // NumberOfTables: no entity-registry count is exposed via MediatR yet.
        // TODO: wire real table count from IDynamicQueryService.EntityRegistry.
        _logger.LogWarning("Dashboard metric 'NumberOfTables' is not yet connected to a real data source.");
        vm.NumberOfTables = 0;

        // NumberOfUsers: no user-management feature exists yet.
        // TODO: wire real user count once user management is implemented.
        _logger.LogWarning("Dashboard metric 'NumberOfUsers' is not yet connected to a real data source.");
        vm.NumberOfUsers = 0;

        var audits = await _mediator.Send(new GetAuditsQuery(From: DateTime.UtcNow.AddDays(-7)));
        vm.RecentActivities = audits.Take(10)
            .Select(a => new AuditViewModel
            {
                Timestamp    = a.Timestamp,
                EventType    = a.EventType,
                UserName     = a.UserName,
                Action       = a.Action,
                ResourceType = a.ResourceType
            })
            .ToList();

        vm.RecentProjects = projects.Take(6)
            .Select(p => new ProjectSummaryViewModel { Id = p.Id, Name = p.Name, Description = p.Description })
            .ToList();

        vm.SystemStatus = BuildSystemStatus();

        return View(vm);
    }

    /// <summary>Returns current dashboard metrics as JSON for polling clients.</summary>
    [HttpGet]
    public async Task<IActionResult> Metrics()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        // apis, tables, users: real data sources not yet available.
        // TODO: wire apis from project integration count, tables from entity registry, users from user management.
        return Ok(new
        {
            projects = projects.Count,
            apis     = 0,
            tables   = 0,   // TODO: wire real table count
            users    = 0    // TODO: wire real user count
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds a <see cref="SystemStatusViewModel"/> from real process and GC metrics.
    /// CPU percentage is not available via a single synchronous call and is omitted (0)
    /// until a monitoring service is wired; memory is derived from the process working set
    /// expressed as a fraction of total available memory reported by the GC.
    /// </summary>
    private SystemStatusViewModel BuildSystemStatus()
    {
        var proc    = Process.GetCurrentProcess();
        var gcInfo  = GC.GetGCMemoryInfo();

        // Memory: working-set as a percentage of total available RAM reported by the GC.
        int memPct = gcInfo.TotalAvailableMemoryBytes > 0
            ? (int)Math.Clamp(proc.WorkingSet64 * 100L / gcInfo.TotalAvailableMemoryBytes, 0, 100)
            : 0;

        // CPU: requires periodic sampling — not available as a point-in-time value.
        // TODO: wire real CPU percentage via a background monitoring service.
        _logger.LogWarning("Dashboard metric 'Cpu' is not yet connected to a real data source.");

        return new SystemStatusViewModel
        {
            Cpu           = 0,  // TODO: wire real CPU monitoring
            Memory        = memPct,
            UptimeMinutes = (int)DateTime.UtcNow
                                .Subtract(proc.StartTime.ToUniversalTime())
                                .TotalMinutes
        };
    }
}
