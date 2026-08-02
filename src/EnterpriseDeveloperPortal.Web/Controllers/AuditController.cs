using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class AuditController : Controller
{
    private readonly EnterpriseDeveloperPortal.Application.Auditing.Interfaces.IAuditRepository _auditRepo;
    private readonly EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectRepository _projectRepo;

    public AuditController(EnterpriseDeveloperPortal.Application.Auditing.Interfaces.IAuditRepository auditRepo, EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectRepository projectRepo)
    {
        _auditRepo = auditRepo;
        _projectRepo = projectRepo;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _projectRepo.GetAllDomainAsync();
        ViewBag.Projects = projects;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Query(DateTime? from, DateTime? to, Guid? userId, Guid? projectId)
    {
        var list = await _auditRepo.QueryAsync(from, to, userId, null);
        // filter by project if requested
        if(projectId.HasValue) list = list.Where(a => a.ResourceType == "Project" && a.ResourceIdentifier == projectId.Value.ToString()).ToList();
        return Json(list);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var list = await _auditRepo.QueryAsync();
        var item = list.FirstOrDefault(a => a.Id == id);
        if(item==null) return NotFound();
        return PartialView("_AuditDetails", item);
    }

    [HttpGet]
    public async Task<IActionResult> Replay(Guid id)
    {
        // For safety, replay only select/get actions; here we return a placeholder
        var list = await _auditRepo.QueryAsync();
        var item = list.FirstOrDefault(a => a.Id == id);
        if(item == null) return NotFound();
        // return limited data to client for replay
        return Json(new { canReplay = item.EventType=="Select" || item.EventType=="ApiCall", data = item.ReplayData });
    }
}
