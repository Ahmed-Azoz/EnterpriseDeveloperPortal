using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Web.ViewModels;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class DashboardController : Controller
{
    private readonly IProjectRepository _projectRepo;
    private readonly ISwaggerReader _swaggerReader;
    private readonly IAuditRepository _auditRepo;

    public DashboardController(IProjectRepository projectRepo, ISwaggerReader swaggerReader, IAuditRepository auditRepo)
    {
        _projectRepo = projectRepo;
        _swaggerReader = swaggerReader;
        _auditRepo = auditRepo;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel();

        // Basic counts (use repository calls)
        var projects = await _projectRepo.GetAllAsync();
        vm.NumberOfProjects = projects.Count;

        // APIs: count project integrations that are API type
        var integrations = (await _projectRepo.GetProjectIntegrationsAsync()).ToList();
        vm.NumberOfApis = integrations.Count(i => i.IntegrationType?.ToLower().Contains("swagger") == true || i.IntegrationType?.ToLower().Contains("api") == true);

        // Tables: approximate by reading EF model? For now, set placeholder
        vm.NumberOfTables = 12; // placeholder

        // Users: placeholder count
        vm.NumberOfUsers = 5;

        // Recent activities / audit
        var audits = await _auditRepo.QueryAsync(from: DateTime.UtcNow.AddDays(-7));
        vm.RecentActivities = audits.Take(10).Select(a => new AuditViewModel { Timestamp = a.Timestamp, EventType = a.EventType.ToString(), UserName = a.UserName, Action = a.Action, ResourceType = a.ResourceType }).ToList();

        vm.RecentProjects = projects.Take(6).Select(p => new ProjectSummaryViewModel { Id = p.Id, Name = p.Name, Description = p.Description }).ToList();

        // System status - placeholder
        vm.SystemStatus = new SystemStatusViewModel { Cpu = 23, Memory = 62, UptimeMinutes = (int)DateTime.UtcNow.Subtract(Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalMinutes };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Metrics()
    {
        // Return simple JSON metrics for AJAX
        var projects = await _projectRepo.GetAllAsync();
        var metrics = new { projects = projects.Count, apis = 10, tables = 12, users = 5 };
        return Ok(metrics);
    }
}
