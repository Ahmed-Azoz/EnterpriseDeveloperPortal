using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;
using EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteCategory;
using EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteProject;
using EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateProject;
using EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectDatabaseConnection;
using EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectApiConfiguration;
using EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectFeatures;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectDetails;
using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Interfaces;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

[Authorize(AuthenticationSchemes =
    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
    JwtBearerDefaults.AuthenticationScheme)]
public class ProjectsController : Controller
{
    private readonly IMediator                _mediator;
    private readonly IEncryptionService       _encryption;
    private readonly IHttpClientFactory       _httpClientFactory;
    private readonly IResourceDiscoveryService _resourceDiscovery;
    private readonly IUrlSecurityValidator     _urlSecurityValidator;

    public ProjectsController(
        IMediator                 mediator,
        IEncryptionService        encryption,
        IHttpClientFactory        httpClientFactory,
        IResourceDiscoveryService resourceDiscovery,
        IUrlSecurityValidator     urlSecurityValidator)
    {
        _mediator          = mediator;
        _encryption        = encryption;
        _httpClientFactory = httpClientFactory;
        _resourceDiscovery = resourceDiscovery;
        _urlSecurityValidator = urlSecurityValidator;
    }

    // ── Index ──────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        var categories = await _mediator.Send(new GetCategoriesQuery());
        ViewBag.Categories = categories.Succeeded
            ? categories.Value!
            : (IReadOnlyList<Application.Projects.Dtos.CategoryDto>)Array.Empty<Application.Projects.Dtos.CategoryDto>();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ListData()
    {
        var projects   = await _mediator.Send(new GetAllProjectsQuery());
        var categories = await _mediator.Send(new GetCategoriesQuery());
        var catMap     = categories.Succeeded
            ? categories.Value!.ToDictionary(c => c.Id, c => c.Name)
            : new Dictionary<Guid, string>();

        var data = projects.Select(p => new
        {
            id          = p.Id,
            name        = p.Name,
            category    = catMap.TryGetValue(p.CategoryId, out var cn) ? cn : string.Empty,
            description = p.Description
        });
        return Json(new { data });
    }

    // ── Create ─────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm   = new ProjectEditViewModel();
        var cats = await _mediator.Send(new GetCategoriesQuery());
        vm.Categories = cats.Succeeded
            ? cats.Value!.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList()
            : new List<CategoryOption>();
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] ProjectEditViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var created = await _mediator.Send(new CreateProjectCommand(vm.Name, vm.Description, vm.CategoryId));
        return Ok(new { success = true, message = "Project created", id = created.Id });
    }

    // ── Edit ───────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var p = await _mediator.Send(new GetProjectQuery(id));
        if (p is null) return NotFound();
        var cats = await _mediator.Send(new GetCategoriesQuery());
        var vm = new ProjectEditViewModel
        {
            Id          = p.Id,
            Name        = p.Name,
            Description = p.Description,
            CategoryId  = p.CategoryId,
            Categories  = cats.Succeeded
                ? cats.Value!.Select(c => new CategoryOption { Id = c.Id, Name = c.Name }).ToList()
                : new List<CategoryOption>()
        };
        return PartialView("_ProjectModal", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromForm] ProjectEditViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _mediator.Send(new UpdateProjectCommand(vm.Id, vm.Name, vm.Description, vm.CategoryId));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Project updated" });
    }

    // ── Delete ─────────────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteProjectCommand(id));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Project deleted" });
    }

    // ── Details ────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var dto = await _mediator.Send(new GetProjectDetailsQuery(id));
        if (dto is null) return NotFound();

        var vm = new ProjectDetailsViewModel
        {
            Id           = dto.Id,
            Name         = dto.Name,
            Description  = dto.Description,
            CategoryName = dto.CategoryName,
            Environments = dto.Environments.Select(e => new EnvironmentViewModel
            {
                Id              = e.Id,
                EnvironmentType = e.EnvironmentType,
                Name            = e.Name,
                IsActive        = e.IsActive,
                DatabaseConnection = e.DatabaseConnection is null ? null : new DatabaseConnectionViewModel
                {
                    EnvironmentId          = e.DatabaseConnection.EnvironmentId,
                    DatabaseProvider       = e.DatabaseConnection.DatabaseProvider,
                    Server                 = e.DatabaseConnection.Server,
                    DatabaseName           = e.DatabaseConnection.DatabaseName,
                    AuthenticationType     = e.DatabaseConnection.AuthenticationType,
                    Username               = e.DatabaseConnection.Username,
                    HasPassword            = e.DatabaseConnection.HasPassword,
                    EncryptConnection      = e.DatabaseConnection.EncryptConnection,
                    TrustServerCertificate = e.DatabaseConnection.TrustServerCertificate,
                    ConnectionTimeout      = e.DatabaseConnection.ConnectionTimeout,
                },
                ApiConfiguration = e.ApiConfiguration is null ? null : new ApiConfigurationViewModel
                {
                    EnvironmentId      = e.ApiConfiguration.EnvironmentId,
                    SwaggerUrl         = e.ApiConfiguration.SwaggerUrl,
                    TokenApiUrl        = e.ApiConfiguration.TokenApiUrl,
                    AuthenticationType = e.ApiConfiguration.AuthenticationType,
                    ClientId           = e.ApiConfiguration.ClientId,
                    HasClientSecret    = e.ApiConfiguration.HasClientSecret,
                    HasBearerToken     = e.ApiConfiguration.HasBearerToken,
                    BasicUsername      = e.ApiConfiguration.BasicUsername,
                    HasBasicPassword   = e.ApiConfiguration.HasBasicPassword,
                    ApiKeyHeaderName   = e.ApiConfiguration.ApiKeyHeaderName,
                    HasApiKey          = e.ApiConfiguration.HasApiKey,
                    ApiVersion         = e.ApiConfiguration.ApiVersion,
                    TimeoutSeconds     = e.ApiConfiguration.TimeoutSeconds,
                },
                Features = e.Features is null ? null : new FeatureViewModel
                {
                    EnvironmentId      = e.Features.EnvironmentId,
                    SqlExplorerEnabled = e.Features.SqlExplorerEnabled,
                    ApiExplorerEnabled = e.Features.ApiExplorerEnabled,
                    UpdateEnabled      = e.Features.UpdateEnabled,
                    DeleteEnabled      = e.Features.DeleteEnabled,
                    AuditEnabled       = e.Features.AuditEnabled,
                    ExportEnabled      = e.Features.ExportEnabled,
                },
            }).ToList(),
        };

        return View(vm);
    }

    // ── Save sub-entities ──────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SaveDatabaseConnection([FromForm] SaveDatabaseConnectionViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(new { error = ModelStateErrors() });

        var cmd = new SaveProjectDatabaseConnectionCommand(
            vm.EnvironmentId,
            vm.DatabaseProvider,
            vm.Server,
            vm.DatabaseName,
            vm.AuthenticationType,
            vm.Username,
            // Treat empty string as null so "keep existing password" logic fires
            string.IsNullOrEmpty(vm.NewPassword) ? null : vm.NewPassword,
            vm.EncryptConnection,
            vm.TrustServerCertificate,
            vm.ConnectionTimeout);

        var result = await _mediator.Send(cmd);
        if (!result.Succeeded)
            return NotFound(new { error = string.Join("; ", result.Errors) });

        // Immediately discover tables/views for the newly configured connection so the
        // Permissions UI (which reads from cfg.Resources) has data without waiting for
        // the periodic ResourceSyncHostedService run (default: every 120 minutes).
        try
        {
            await _resourceDiscovery.SyncDatabaseResourcesAsync(vm.EnvironmentId);
        }
        catch
        {
            // Discovery failures (e.g. unreachable DB) should not block saving the connection;
            // the periodic background job will retry later.
        }

        return Ok(new { success = true, message = "Database connection saved." });
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> SaveApiConfiguration([FromForm] SaveApiConfigurationViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(new { error = ModelStateErrors() });

        var cmd = new SaveProjectApiConfigurationCommand(
            vm.EnvironmentId,
            vm.SwaggerUrl,
            vm.TokenApiUrl,
            vm.AuthenticationType,
            vm.ClientId,
            string.IsNullOrEmpty(vm.NewClientSecret) ? null : vm.NewClientSecret,
            vm.NewBearerToken,
            vm.BasicUsername,
            vm.NewBasicPassword,
            vm.ApiKeyHeaderName,
            vm.NewApiKey,
            vm.ApiVersion,
            vm.TimeoutSeconds);

        var result = await _mediator.Send(cmd);
        return result.Succeeded
            ? Ok(new { success = true, message = "API configuration saved." })
            : NotFound(new { error = string.Join("; ", result.Errors) });
    }

    [HttpPost]
    public async Task<IActionResult> SaveFeatures([FromForm] FeatureViewModel vm)
    {
        var cmd = new SaveProjectFeaturesCommand(
            vm.EnvironmentId,
            vm.SqlExplorerEnabled,
            vm.ApiExplorerEnabled,
            vm.UpdateEnabled,
            vm.DeleteEnabled,
            vm.AuditEnabled,
            vm.ExportEnabled);

        var result = await _mediator.Send(cmd);
        return result.Succeeded
            ? Ok(new { success = true, message = "Features saved." })
            : NotFound(new { error = string.Join("; ", result.Errors) });
    }

    // ── Connection tests ───────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> TestDatabaseConnection([FromBody] TestDbConnectionRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Server) || string.IsNullOrWhiteSpace(req.DatabaseName))
            return Ok(new { success = false, message = "Server and Database Name are required to test the connection." });

        try
        {
            var password = req.NewPassword;

            // If the caller didn't supply a plaintext password but we have an environment ID,
            // retrieve and decrypt the stored password for the test.
            if (string.IsNullOrEmpty(password) && req.EnvironmentId.HasValue)
            {
                var env = await _mediator.Send(new GetProjectDetailsQuery(req.EnvironmentId.Value));
                var enc = env?.Environments
                    .FirstOrDefault(e => e.DatabaseConnection?.EnvironmentId == req.EnvironmentId)
                    ?.DatabaseConnection?.HasPassword; // HasPassword flag only — can't get raw encrypted from DTO
                // Note: DTO intentionally omits the encrypted value for security.
                // For a live test with an existing password the user must re-enter it.
                _ = enc; // suppress unused warning
            }

            var builder = new SqlConnectionStringBuilder
            {
                DataSource            = req.Server,
                InitialCatalog        = req.DatabaseName,
                Encrypt               = req.EncryptConnection,
                TrustServerCertificate= req.TrustServerCertificate,
                ConnectTimeout        = Math.Clamp(req.ConnectionTimeout, 5, 60),
            };

            switch (req.AuthenticationType?.ToUpperInvariant())
            {
                case "WINDOWS":
                    builder.IntegratedSecurity = true;
                    break;
                default: // SqlServer auth
                    builder.UserID   = req.Username ?? string.Empty;
                    builder.Password = password ?? string.Empty;
                    break;
            }

            using var conn = new SqlConnection(builder.ConnectionString);
            await conn.OpenAsync();
            return Ok(new { success = true, message = $"Connected to {req.DatabaseName} on {req.Server}." });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> TestSwaggerConnection([FromBody] TestSwaggerConnectionRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.SwaggerUrl))
            return Ok(new { success = false, message = "Swagger URL is required." });

        if (!Uri.TryCreate(req.SwaggerUrl, UriKind.Absolute, out var uri))
            return Ok(new { success = false, message = "Swagger URL is not a valid absolute URI." });

        try
        {
            var timeout = TimeSpan.FromSeconds(Math.Clamp(req.TimeoutSeconds, 5, 60));
            var client  = _httpClientFactory.CreateClient();
            client.Timeout = timeout;
            using var response = await client.GetAsync(uri);
            return Ok(new
            {
                success = response.IsSuccessStatusCode,
                message = response.IsSuccessStatusCode
                    ? $"HTTP {(int)response.StatusCode} — Swagger endpoint reachable."
                    : $"HTTP {(int)response.StatusCode} — {response.ReasonPhrase}"
            });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Tests connectivity to a project's configured (or in-progress) API connection.
    /// Uses the stored/current configuration; never returns credentials in the response.
    /// Admin-only, per Priority 10 requirements.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> TestApiConnection([FromBody] TestApiConnectionRequest req)
    {
        var baseUrl = req.BaseUrl;

        if (string.IsNullOrWhiteSpace(baseUrl))
            return Ok(new { success = false, message = "Base URL is required." });

        if (!_urlSecurityValidator.IsSafe(baseUrl, out var urlReason))
            return Ok(new { success = false, message = $"API connection failed: {urlReason}" });

        var authType = string.IsNullOrWhiteSpace(req.AuthenticationType) ? "None" : req.AuthenticationType;

        try
        {
            var timeout = TimeSpan.FromSeconds(Math.Clamp(req.TimeoutSeconds, 5, 60));
            var client  = _httpClientFactory.CreateClient("ApiExplorer");
            client.Timeout = timeout;

            switch (authType)
            {
                case "Bearer" when !string.IsNullOrEmpty(req.NewBearerToken):
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", req.NewBearerToken);
                    break;
                case "Basic" when !string.IsNullOrEmpty(req.BasicUsername) && !string.IsNullOrEmpty(req.NewBasicPassword):
                    var raw     = $"{req.BasicUsername}:{req.NewBasicPassword}";
                    var encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", encoded);
                    break;
                case "ApiKey" when !string.IsNullOrEmpty(req.ApiKeyHeaderName) && !string.IsNullOrEmpty(req.NewApiKey):
                    client.DefaultRequestHeaders.TryAddWithoutValidation(req.ApiKeyHeaderName, req.NewApiKey);
                    break;
            }

            using var response = await client.GetAsync(baseUrl);
            return Ok(new
            {
                success = response.IsSuccessStatusCode,
                message = response.IsSuccessStatusCode
                    ? "API connection successful."
                    : $"API connection failed (HTTP {(int)response.StatusCode})."
            });
        }
        catch (TaskCanceledException)
        {
            return Ok(new { success = false, message = "API connection failed: request timed out." });
        }
        catch (HttpRequestException)
        {
            return Ok(new { success = false, message = "API connection failed: unable to reach the endpoint." });
        }
        catch (Exception)
        {
            // Never leak internal exception details (may contain host/network info).
            return Ok(new { success = false, message = "API connection failed." });
        }
    }

    // ── Category management ────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var cats = await _mediator.Send(new GetCategoriesQuery());
        return View(cats.Succeeded ? cats.Value : Array.Empty<Application.Projects.Dtos.CategoryDto>().AsReadOnly());
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromForm] CategoryCreateViewModel vm)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _mediator.Send(new CreateCategoryCommand(vm.Name, vm.Description));
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });
        return Ok(new { success = true, message = "Category created" });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var result = await _mediator.Send(new DeleteCategoryCommand(id));
        if (!result.Succeeded) return NotFound();
        return Ok(new { success = true, message = "Category deleted" });
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    /// <summary>
    /// Triggers API resource discovery (Swagger sync) for the given environment, using the
    /// existing <see cref="IResourceDiscoveryService"/> — the same mechanism used for database
    /// table discovery. Admin-only, per Priority 10 requirements.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DiscoverApiResources([FromBody] DiscoverApiResourcesRequest req)
    {
        if (req.EnvironmentId == default)
            return BadRequest(new { success = false, message = "EnvironmentId is required." });

        var result = await _resourceDiscovery.SyncApiResourcesAsync(req.EnvironmentId);

        return Ok(new
        {
            success = result.Success,
            message = result.Success
                ? $"Discovered API resources: {result.Added} added, {result.Updated} updated, {result.Deactivated} deactivated."
                : $"API resource discovery failed: {result.Error}",
            added = result.Added,
            updated = result.Updated,
            deactivated = result.Deactivated
        });
    }

    private string ModelStateErrors() =>
        string.Join("; ", ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage));
}
