using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Explorer;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class ExplorerController : Controller
{
    private readonly IProjectRepository _projectRepo;
    private readonly IDynamicQueryService _dynamicQuery;
    private readonly EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectIntegrationRepository _integrationRepo;

    public ExplorerController(IProjectRepository projectRepo, IDynamicQueryService dynamicQuery, EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectIntegrationRepository integrationRepo)
    {
        _projectRepo = projectRepo;
        _dynamicQuery = dynamicQuery;
        _integrationRepo = integrationRepo;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _projectRepo.GetAllDomainAsync();
        return View(projects);
    }

    [HttpGet]
    public async Task<IActionResult> GetTables(Guid projectId)
    {
        // Use ProjectIntegrationRepository to fetch entity metadata or return a simple list of example tables
        // For now return placeholders
        var tables = new[] { "Users", "Orders", "Products", "AuditLogs" };
        return Json(tables);
    }

    [HttpPost]
    public async Task<IActionResult> Execute([FromBody] ExplorerRequest request)
    {
        // request contains projectId, tableName, action, condition group, paging, sorts
        // Map table name to DTO type: for simplicity, we'll assume tableName corresponds to entity in persistence assembly
        var typeName = "EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities." + request.TableName;
        var asm = typeof(EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext).Assembly;
        var type = asm.GetType(typeName);
        if (type == null) return BadRequest(new { error = "Unknown table" });

        var method = typeof(IDynamicQueryService).GetMethods().First(m => m.Name == "QueryAsync");
        var gen = method.MakeGenericMethod(type);

        var queryReqType = typeof(QueryRequest<>).MakeGenericType(type);
        var queryReq = Activator.CreateInstance(queryReqType);
        // populate pagination
        var pag = Activator.CreateInstance(typeof(Pagination)) as Pagination;
        pag.Page = request.Page;
        pag.PageSize = request.PageSize;
        queryReqType.GetProperty("Pagination")?.SetValue(queryReq, pag);

        // Set filter - convert request.ConditionGroup to domain ConditionGroup
        queryReqType.GetProperty("Filter")?.SetValue(queryReq, request.ConditionGroup);

        var task = (Task)gen.Invoke(_dynamicQuery, new object[] { queryReq, CancellationToken.None })!;
        await task.ConfigureAwait(false);
        var resultProp = task.GetType().GetProperty("Result")!;
        var res = resultProp.GetValue(task);

        return Json(res);
    }
}
