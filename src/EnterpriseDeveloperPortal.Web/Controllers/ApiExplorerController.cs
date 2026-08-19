using System.Diagnostics;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Commands.ExecuteApi;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;
using EnterpriseDeveloperPortal.Application.Authorization;
using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using EnterpriseDeveloperPortal.Application.Auditing.Services;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Web.ViewModels;
using AppAuthResult = EnterpriseDeveloperPortal.Application.Authorization.AuthorizationResult;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Provides the API Explorer UI and its supporting JSON endpoints.
/// <para>
/// Two flows are supported:
/// <list type="bullet">
///   <item><b>Manual-URL flow</b> (Sprint 2 legacy): user types a Swagger URL directly.</item>
///   <item><b>Environment-driven flow</b> (Sprint 3): user selects a project → environment →
///         operations are loaded from the environment's configured Swagger URL, authenticated
///         with the environment's token configuration, and authorized via <see cref="IAuthorizationEngine"/>.</item>
/// </list>
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes =
    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
    JwtBearerDefaults.AuthenticationScheme)]
public class ApiExplorerController : Controller
{
    private readonly IMediator                       _mediator;
    private readonly IProjectEnvironmentRepository   _environments;
    private readonly ISwaggerReader                  _swaggerReader;
    private readonly IApiExecutionService            _apiExecution;
    private readonly IAuthorizationEngine            _authEngine;
    private readonly ICurrentUserService             _currentUser;
    private readonly AuditService                    _audit;
    private readonly ILogger<ApiExplorerController>  _logger;

    public ApiExplorerController(
        IMediator                      mediator,
        IProjectEnvironmentRepository  environments,
        ISwaggerReader                 swaggerReader,
        IApiExecutionService           apiExecution,
        IAuthorizationEngine           authEngine,
        ICurrentUserService            currentUser,
        AuditService                   audit,
        ILogger<ApiExplorerController> logger)
    {
        _mediator      = mediator;
        _environments  = environments;
        _swaggerReader = swaggerReader;
        _apiExecution  = apiExecution;
        _authEngine    = authEngine;
        _currentUser   = currentUser;
        _audit         = audit;
        _logger        = logger;
    }

    // ── Page ──────────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        var vm = new ApiExplorerIndexModel
        {
            Projects = projects.Select(p => new Domain.Entities.Project
            {
                Id          = p.Id,
                Name        = p.Name,
                Description = p.Description,
                CategoryId  = p.CategoryId,
            }).ToList(),
        };
        return View(vm);
    }

    // ── Manual-URL flow (legacy, unchanged) ───────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetControllers(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return Json(Array.Empty<string>());
        var result = await _mediator.Send(new ReadSwaggerQuery(url));
        if (!result.Succeeded || result.Value is null) return Json(Array.Empty<string>());
        return Json(result.Value.Operations.Select(o => o.Path).Distinct().ToArray());
    }

    [HttpGet]
    public async Task<IActionResult> GetOperations(string url, string path)
    {
        if (string.IsNullOrWhiteSpace(url)) return Json(Array.Empty<object>());
        var result = await _mediator.Send(new ReadSwaggerQuery(url));
        if (!result.Succeeded || result.Value is null) return Json(Array.Empty<object>());
        return Json(result.Value.Operations.Where(o => o.Path == path).ToArray());
    }

    /// <summary>
    /// Legacy execute endpoint — used by the manual-URL flow.
    /// Authorization is enforced via <see cref="IAuthorizationEngine"/> before execution.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Execute([FromBody] ApiExecuteRequest request, CancellationToken ct)
    {
        // Authorization — every execution path must go through the engine
        var identityRoles = User.Claims
            .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
            .Select(c => c.Value).ToList();

        var authResult = await _authEngine.EvaluateAsync(new AuthorizationRequest
        {
            UserId        = _currentUser.UserId,
            UserName      = _currentUser.UserName,
            IdentityRoles = identityRoles,
            Operation     = "GET",
            ResourceType  = "Api",
            ResourceName  = request.Path ?? string.Empty,
            EnvironmentId = null,
            ProjectId     = null,
        }, ct);

        if (!authResult.IsAllowed)
            return StatusCode(403, new { error = authResult.Reason ?? "Access denied." });

        var result = await _mediator.Send(
            new ExecuteApiCommand(request.SwaggerUrl, request.Path, request.OperationId, request.QueryParameters));
        if (!result.Succeeded)
            return BadRequest(new { error = result.Errors.FirstOrDefault() ?? "Execution failed" });
        return Ok(new { raw = result.Value });
    }

    // ── Environment-driven flow (Sprint 3) ────────────────────────────────────

    /// <summary>
    /// Returns environments for <paramref name="projectId"/> that have
    /// <c>ApiExplorerEnabled = true</c> and a configured Swagger URL.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetApiEnvironments(
    Guid projectId,
    CancellationToken ct)
    {
        var envs = await _environments.GetByProjectIdAsync(projectId, ct);

        var dto = envs
            .Where(e =>
                e.Features?.ApiExplorerEnabled == true &&
                !string.IsNullOrEmpty(e.ApiConfiguration?.SwaggerUrl))
            .Select(e => new
            {
                id = e.Id,
                name = e.Name,
                type = e.EnvironmentType.ToString()
            })
            .ToList();

        return Json(dto);
    }

    /// <summary>
    /// Loads the Swagger document from the environment's configured URL.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetEnvironmentSwagger(Guid environmentId, CancellationToken ct)
    {
        var env = await _environments.GetByIdAsync(environmentId, ct);
        if (env?.ApiConfiguration?.SwaggerUrl is null)
            return BadRequest(new { error = "No Swagger URL configured for this environment." });

        var swagger = await _swaggerReader.ReadAsync(env.ApiConfiguration.SwaggerUrl, ct);
        if (swagger is null)
            return BadRequest(new { error = "Failed to load Swagger document." });

        return Json(new
        {
            title   = swagger.Title,
            version = swagger.Version,
            paths   = swagger.Operations.Select(o => o.Path).Distinct(),
            operations = swagger.Operations.Select(o => new
            {
                o.Path, o.Method, o.OperationId, o.Summary, o.Description,
                parameters = o.Parameters.Select(p => new
                {
                    p.Name, p.In, p.Required, p.Type, p.Description, p.EnumValues,
                }),
            }),
        });
    }

    /// <summary>
    /// Environment-driven execute endpoint.
    /// Flow: Feature flag → AuthorizationEngine → token → HTTP call → Audit.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ExecuteFromEnvironment(
        [FromBody] ApiEnvironmentExecuteRequest request,
        CancellationToken ct)
    {
        try
        {
            // 1. Load environment + feature flag check
            var env = await _environments.GetByIdAsync(request.EnvironmentId, ct);
            if (env?.Features?.ApiExplorerEnabled != true)
                return StatusCode(403, new { error = "API Explorer is not enabled for this environment." });

            var apiConfig = env.ApiConfiguration;
            if (string.IsNullOrEmpty(apiConfig?.SwaggerUrl))
                return BadRequest(new { error = "No Swagger URL configured for this environment." });
            // 2. Load Swagger + resolve operation
            var swagger = await _swaggerReader.ReadAsync(
                apiConfig.SwaggerUrl,
                ct);
            if (swagger is null)
            {
                return BadRequest(new
                {
                    error = "Failed to load Swagger document."
                });
            }
            var operation = swagger.Operations.FirstOrDefault(
                o =>
                    o.Path == request.Path &&
                    o.OperationId == request.OperationId);
            if (operation is null)
            {
                return NotFound(new
                {
                    error = $"Operation '{request.OperationId}' not found."
                });
            }
            // 3. Authorization engine
            var authResult = await EvaluateAuthorizationAsync(
                env.ProjectId,
                request.EnvironmentId,
                operation.Method,
                operation.Path,
                ct);

            if (!authResult.IsAllowed)
            {
                return StatusCode(
                    403,
                    new
                    {
                        error = authResult.Reason
                    });
            }
            // 4. Execute with proper token
            var sw     = Stopwatch.StartNew();
            var result = await _apiExecution.ExecuteGetAsync(
                swagger, operation, request.QueryParameters, apiConfig, ct);
            sw.Stop();

            // 5. Audit (failure must not abort the response)
            await RecordApiAuditAsync(
                env.ProjectId, request.EnvironmentId,
                request.Path, operation.Method,
                result.Succeeded ? result.Value!.StatusCode : 0,
                result.Succeeded ? result.Value!.ResponseSizeBytes : 0,
                result.Succeeded && result.Value!.IsSuccess,
                sw.Elapsed, ct);

            // result.Succeeded reflects whether the outbound HTTP call itself completed
            // (i.e. an application-level failure such as an unsafe URL, timeout, or
            // unexpected exception). A remote non-2xx status (400/404/500/etc.) is still
            // a "succeeded" execution and its actual status/body must be preserved and
            // returned to the caller as-is - never collapsed into a generic error.
            if (!result.Succeeded)
                return BadRequest(new { error = result.Errors.FirstOrDefault() ?? "Execution failed." });

            return Ok(new
            {
                raw        = result.Value!.Body,
                statusCode = result.Value.StatusCode,
                sizeBytes  = result.Value.ResponseSizeBytes,
                durationMs = (long)result.Value.Duration.TotalMilliseconds,
                isSuccess  = result.Value.IsSuccess,
            });
        }
        catch (Exception ex)
        {
            // Any unexpected exception in the load/authorize/execute sequence (e.g. Swagger
            // parsing edge cases, authorization engine failures) must still return JSON so the
            // API Explorer UI's fetch()/response.json() flow doesn't break, while preserving
            // full exception/stack-trace logging for diagnostics.
            _logger.LogError(ex,
                "ApiExplorerController: unexpected error executing environment {EnvironmentId}, path {Path}, operation {OperationId}.",
                request.EnvironmentId, request.Path, request.OperationId);
            return StatusCode(500, new { error = "An unexpected error occurred while processing your request." });
        }
    }

    // ── Private helpers

    private async Task<AppAuthResult> EvaluateAuthorizationAsync(
    Guid projectId,
    Guid environmentId,
    string method,
    string path,
    CancellationToken ct)
    {
        var identityRoles = User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();
        return await _authEngine.EvaluateAsync(
            new AuthorizationRequest
            {
                UserId = _currentUser.UserId,
                UserName = _currentUser.UserName,
                IdentityRoles = identityRoles,
                Operation = method,
                ResourceType = "API",
                ResourceName = path,
                ProjectId = projectId,
                EnvironmentId = environmentId
            },
            ct);
    }

    private async Task RecordApiAuditAsync(
        Guid      projectId,
        Guid      environmentId,
        string    path,
        string    method,
        int       statusCode,
        long      responseSizeBytes,
        bool      success,
        TimeSpan  duration,
        CancellationToken ct)
    {
        try
        {
            await _audit.RecordAsync(
                eventType:         Domain.Entities.AuditEventType.ApiCall,
                userId:            _currentUser.UserId,
                userName:          _currentUser.UserName,
                resourceType:      "API",
                resourceId:        path,
                action:            method,
                oldValue:          null,
                newValue:          new { statusCode, responseSizeBytes, success },
                projectId:         projectId,
                environmentId:     environmentId,
                executionDuration: duration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ApiExplorerController: audit recording failed.");
        }
    }

    // ── Swagger cache management (Sprint 4) ──────────────────────────────────

    /// <summary>
    /// Invalidates the Swagger document cache for a single URL, or all URLs if
    /// <paramref name="url"/> is omitted.  Requires the <c>AdminOnly</c> policy.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly", AuthenticationSchemes =
        Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
        JwtBearerDefaults.AuthenticationScheme)]
    public IActionResult RefreshSwaggerCache([FromQuery] string? url = null)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            _swaggerReader.InvalidateAll();
            return Ok(new { message = "All Swagger cache entries invalidated." });
        }

        _swaggerReader.InvalidateCache(url);
        return Ok(new { message = $"Cache invalidated for: {url}" });
    }
}

/// <summary>Request body for the environment-driven execute endpoint.</summary>
public sealed class ApiEnvironmentExecuteRequest
{
    public Guid                         EnvironmentId    { get; set; }
    public string                       Path             { get; set; } = string.Empty;
    public string                       OperationId      { get; set; } = string.Empty;
    public Dictionary<string, string?>  QueryParameters  { get; set; } = new();
}
