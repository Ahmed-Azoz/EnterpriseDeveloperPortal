using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

namespace EnterpriseDeveloperPortal.Web.Controllers;

public class ApiExplorerController : Controller
{
    private readonly EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.ISwaggerReader _swaggerReader;
    private readonly EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.IApiExecutionService _apiExec;
    private readonly EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectIntegrationRepository _integrationRepo;
    private readonly EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectRepository _projectRepo;

    public ApiExplorerController(ISwaggerReader swaggerReader, IApiExecutionService apiExec, EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectIntegrationRepository integrationRepo, EnterpriseDeveloperPortal.Application.Projects.Interfaces.IProjectRepository projectRepo)
    {
        _swaggerReader = swaggerReader;
        _apiExec = apiExec;
        _integrationRepo = integrationRepo;
        _projectRepo = projectRepo;
    }

    public async Task<IActionResult> Index()
    {
        // load projects
        var projects = await _projectRepo.GetAllDomainAsync();
        return View(projects);
    }

    [HttpGet]
    public async Task<IActionResult> GetControllers(string url)
    {
        if(string.IsNullOrWhiteSpace(url)) return Json(new string[0]);
        var swagger = await _swaggerReader.ReadAsync(url);
        if(swagger == null) return Json(new string[0]);
        // group operations by controller path (naive: segment after first slash)
        var groups = swagger.Operations.Select(o => o.Path).Distinct().ToList();
        return Json(groups);
    }

    [HttpGet]
    public async Task<IActionResult> GetOperations(string url, string path)
    {
        var swagger = await _swaggerReader.ReadAsync(url);
        if(swagger == null) return Json(new SwaggerOperationDto[0]);
        var ops = swagger.Operations.Where(o => o.Path == path).ToList();
        return Json(ops);
    }

    [HttpPost]
    public async Task<IActionResult> Execute([FromBody] ApiExecuteRequest request)
    {
        var swagger = await _swaggerReader.ReadAsync(request.SwaggerUrl);
        if(swagger == null) return BadRequest(new { error = "Failed to load swagger" });
        var op = swagger.Operations.FirstOrDefault(o => o.Path == request.Path && o.OperationId == request.OperationId);
        if(op == null) return BadRequest(new { error = "Operation not found" });

        // execute via IApiExecutionService
        var result = await _apiExec.ExecuteGetAsync(swagger, op, request.QueryParameters);
        if(!result.Succeeded) return BadRequest(new { error = "Execution failed" });
        return Ok(new { raw = result.Value });
    }
}
