using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Authentication;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseDeveloperPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        // ApplicationDbContext is already registered as scoped by AddDbContext — no duplicate needed.
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork, Infrastructure.Persistence.UnitOfWork.UnitOfWork>();

        // Generic repository (infrastructure-internal; module repos use their own interfaces)
        services.AddScoped(typeof(Infrastructure.Persistence.Interfaces.IGenericRepository<,>),
                            typeof(Infrastructure.Persistence.Repositories.GenericRepository<,>));

        // Encryption — uses the Data Protection key ring configured in Program.cs
        services.AddScoped<IEncryptionService, EncryptionService>();

        // SSRF guard for externally-supplied API URLs (Base URL / Swagger URL)
        services.AddSingleton<IUrlSecurityValidator, SsrfUrlValidator>();

        // Projects module
        services.AddScoped<Application.Projects.Interfaces.ICategoryRepository,
                            Infrastructure.Persistence.Repositories.CategoryRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectRepository,
                            Infrastructure.Persistence.Repositories.ProjectRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectEnvironmentRepository,
                            Infrastructure.Persistence.Repositories.ProjectEnvironmentRepository>();

        // Permissions module
        services.AddScoped<Application.Permissions.Interfaces.IRoleRepository,       Infrastructure.Persistence.Repositories.RoleRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IPermissionRepository, Infrastructure.Persistence.Repositories.PermissionRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IRolePermissionRepository, Infrastructure.Persistence.Repositories.RolePermissionRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IPermissionAssignmentRepository, Infrastructure.Persistence.Repositories.PermissionAssignmentRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IUserRoleRepository, Infrastructure.Persistence.Repositories.UserRoleRepository>();
        services.AddScoped<IUserLookupService, Infrastructure.Services.UserLookupService>();

        // Auditing module
        services.AddScoped<Application.Auditing.Interfaces.IAuditRepository, Infrastructure.Persistence.Repositories.AuditRepository>();
        services.AddScoped<Application.Auditing.Services.AuditService>();

        // Administration module
        services.AddScoped<Application.Administration.Interfaces.ISettingRepository, Infrastructure.Persistence.Repositories.SettingRepository>();

        // Explorer (portal internal entities — Category, Project, Role, etc.)
        services.AddScoped<Application.Explorer.IDynamicQueryService, Infrastructure.Explorer.DynamicQueryService>();

        // SQL Explorer (external project databases)
        services.AddScoped<Application.SqlExplorer.Interfaces.ISchemaReader,        Infrastructure.SqlExplorer.SchemaReader>();
        services.AddScoped<Application.SqlExplorer.Interfaces.ISqlExecutionService,  Infrastructure.SqlExplorer.SqlExecutionService>();
        // ISqlAuthorizationService removed — replaced by IAuthorizationEngine (Sprint 1)

        // Sprint 1 — Enterprise Authorization Engine
        services.AddScoped<Application.Authorization.Interfaces.IAuthorizationEngine,
                            Infrastructure.Authorization.AuthorizationEngine>();

        // Non-admin UI scoping — derives which projects a user may see (Dashboard/Projects list)
        services.AddScoped<Application.Authorization.Interfaces.IAuthorizedProjectsService,
                            Infrastructure.Authorization.AuthorizedProjectsService>();

        // Sprint 1 — Database Connection Factory (single authorised source of SqlConnection)
        services.AddScoped<Application.Common.Interfaces.IDatabaseConnectionFactory,
                            Infrastructure.DatabaseConnection.DatabaseConnectionFactory>();

        // Portal settings — bound from "Portal" section, defaults apply when section is absent
        services.Configure<Application.Common.Settings.PortalSettings>(
            configuration.GetSection(Application.Common.Settings.PortalSettings.SectionName));

        // API Explorer — typed HttpClient + execution service
        // AllowAutoRedirect is disabled so an SSRF-checked host cannot be silently
        // redirected to a different (potentially internal) host; SwaggerReader/ApiExecutionService
        // only ever call the validated URL directly.
        services.AddHttpClient<Application.ApiExplorer.Interfaces.ISwaggerReader, Infrastructure.ApiExplorer.SwaggerReader>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<Application.ApiExplorer.Interfaces.IApiExecutionService, Infrastructure.ApiExplorer.ApiExecutionService>();
        services.AddHttpClient("ApiExplorer")
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddHttpClient("TokenAcquisition")
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<Application.ResourceDiscovery.Interfaces.IResourceDiscoveryService,
                           Infrastructure.ResourceDiscovery.ResourceDiscoveryService>();
        services.AddMemoryCache();

        // Monitoring — singletons: hold health state across requests
        services.AddSingleton<Application.Monitoring.IConnectionHealthService,
                              Infrastructure.Monitoring.ConnectionHealthService>();
        services.AddSingleton<Application.Monitoring.IApiHealthService,
                              Infrastructure.Monitoring.ApiHealthService>();

        // Notifications — DB-backed singleton (IServiceScopeFactory for scoped DB access)
        services.AddSingleton<Application.Notifications.INotificationService,
                              Infrastructure.Notifications.DbNotificationService>();

        // Connection health history
        services.AddScoped<Application.Monitoring.IConnectionHealthHistoryRepository,
                           Infrastructure.Persistence.Repositories.ConnectionHealthHistoryRepository>();

        // API health history
        services.AddScoped<Application.Monitoring.IApiHealthHistoryRepository,
                           Infrastructure.Persistence.Repositories.ApiHealthHistoryRepository>();

        // Saved operations
        services.AddScoped<Application.SavedOperations.ISavedOperationRepository,
                           Infrastructure.Persistence.Repositories.SavedOperationRepository>();

        // Reports
        services.AddScoped<Application.Reports.IReportService,
                           Infrastructure.Reports.ReportService>();

        // System logs
        services.AddScoped<Application.Administration.Interfaces.ISystemLogService,
                            Infrastructure.SystemLogs.SystemLogService>();

        // Background jobs — singleton holds execution history in-process
        services.AddSingleton<Application.BackgroundJobs.Interfaces.IBackgroundJobService,
                               Infrastructure.BackgroundJobs.InMemoryBackgroundJobService>();

        // Cache management
        services.AddScoped<Application.CacheManagement.Interfaces.ICacheManagementService,
                            Infrastructure.CacheManagement.MemoryCacheManagementService>();

        // ── ASP.NET Core Identity ─────────────────────────────────────────────
        // Dedicated DbContext keeps Identity table migrations independent of domain migrations.
        services.AddDbContext<AuthenticationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.MigrationsAssembly(typeof(AuthenticationDbContext).Assembly.FullName)));

        // AddIdentityCore (not AddIdentity) intentionally avoids overwriting the
        // authentication scheme pipeline already configured in Program.cs.
        services.AddIdentityCore<IdentityUser>(options =>
            {
                options.Password.RequireDigit           = true;
                options.Password.RequireLowercase       = true;
                options.Password.RequireUppercase       = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength         = 6;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AuthenticationDbContext>();

        // ── Pluggable authentication provider ─────────────────────────────────
        // Selected by Authentication:Provider in appsettings.json.
        // Controllers depend only on IAuthenticationProvider; they never reference a concrete type.
        var providerName = configuration["Authentication:Provider"] ?? "Local";
        if (providerName.Equals("Company", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IAuthenticationProvider, CompanyIdentityProvider>();
        else
            services.AddScoped<IAuthenticationProvider, LocalIdentityProvider>();

        // ── Health checks ────────────────────────────────────────────────────────────
        // One independent check per DbContext actually registered above. Each check is
        // bounded by Portal:HealthChecks:TimeoutSeconds so a down/unreachable database
        // can never hang the health endpoint or the dashboard. Tagged "db"/"ready" so
        // readiness (/health/ready) includes them while liveness (/health/live) does not.
        var healthCheckTimeoutSeconds = configuration.GetValue<int?>("Portal:HealthChecks:TimeoutSeconds") ?? 10;
        var healthCheckTimeout        = TimeSpan.FromSeconds(healthCheckTimeoutSeconds);

        services.AddHealthChecks()
            .Add(new Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckRegistration(
                "MainDb",
                sp => new Infrastructure.HealthChecks.DbContextConnectivityHealthCheck<ApplicationDbContext>(
                    sp.GetRequiredService<ApplicationDbContext>(), healthCheckTimeout),
                Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy,
                new[] { "db", "ready" },
                healthCheckTimeout))
            .Add(new Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckRegistration(
                "IdentityDb",
                sp => new Infrastructure.HealthChecks.DbContextConnectivityHealthCheck<AuthenticationDbContext>(
                    sp.GetRequiredService<AuthenticationDbContext>(), healthCheckTimeout),
                Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy,
                new[] { "db", "ready" },
                healthCheckTimeout));

        return services;
    }
}
