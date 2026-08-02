using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel();

        var projects = await _mediator.Send(new GetAllProjectsQuery());
        vm.NumberOfProjects = projects.Count;

        // NumberOfApis: no cross-project integration count query exists yet;
        // set to 0 to avoid the non-existent GetProjectIntegrationsAsync() call.
        vm.NumberOfApis = 0;

        // Placeholders — no domain data source exists for these yet
        vm.NumberOfTables = 12;
        vm.NumberOfUsers  = 5;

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

        vm.SystemStatus = new SystemStatusViewModel
        {
            Cpu            = 23,
            Memory         = 62,
            UptimeMinutes  = (int)DateTime.UtcNow
                                .Subtract(Process.GetCurrentProcess().StartTime.ToUniversalTime())
                                .TotalMinutes
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Metrics()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        return Ok(new { projects = projects.Count, apis = 0, tables = 12, users = 5 });
    }
}
