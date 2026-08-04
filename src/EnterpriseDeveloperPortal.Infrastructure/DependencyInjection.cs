using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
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

        // Projects module
        services.AddScoped<Application.Projects.Interfaces.ICategoryRepository,          Infrastructure.Persistence.Repositories.CategoryRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectRepository,           Infrastructure.Persistence.Repositories.ProjectRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectIntegrationRepository,Infrastructure.Persistence.Repositories.ProjectIntegrationRepository>();

        // Permissions module
        services.AddScoped<Application.Permissions.Interfaces.IRoleRepository,       Infrastructure.Persistence.Repositories.RoleRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IPermissionRepository, Infrastructure.Persistence.Repositories.PermissionRepository>();

        // Auditing module
        services.AddScoped<Application.Auditing.Interfaces.IAuditRepository, Infrastructure.Persistence.Repositories.AuditRepository>();
        services.AddScoped<Application.Auditing.Services.AuditService>();

        // Administration module
        services.AddScoped<Application.Administration.Interfaces.ISettingRepository, Infrastructure.Persistence.Repositories.SettingRepository>();

        // Explorer
        services.AddScoped<Application.Explorer.IDynamicQueryService, Infrastructure.Explorer.DynamicQueryService>();

        // API Explorer — typed HttpClient + execution service
        services.AddHttpClient<Application.ApiExplorer.Interfaces.ISwaggerReader, Infrastructure.ApiExplorer.SwaggerReader>();
        services.AddScoped<Application.ApiExplorer.Interfaces.IApiExecutionService, Infrastructure.ApiExplorer.ApiExecutionService>();
        services.AddMemoryCache();

        // System logs
        services.AddScoped<Application.Administration.Interfaces.ISystemLogService,
                            Infrastructure.SystemLogs.SystemLogService>();

        // Background jobs — singleton holds execution history in-process
        services.AddSingleton<Application.BackgroundJobs.Interfaces.IBackgroundJobService,
                               Infrastructure.BackgroundJobs.InMemoryBackgroundJobService>();

        // Cache management
        services.AddScoped<Application.CacheManagement.Interfaces.ICacheManagementService,
                            Infrastructure.CacheManagement.MemoryCacheManagementService>();

        // Health checks — SQL Server and DbContext probes are commented out because they block
        // app.Run() in environments without a reachable SQL Server instance.
        // AddHealthChecks() itself must still be called so that MapHealthChecks() endpoints
        // registered in Program.cs don't throw "Unable to find the required services".
        // TODO: re-enable the probes once SQL Server is available (Task #22).
        services.AddHealthChecks();
        // .AddSqlServer(connectionString, name: "sqlserver", tags: new[] { "db", "sql", "sqlserver" })
        // .AddDbContextCheck<ApplicationDbContext>("dbcontext", tags: new[] { "db", "efcore" });

        return services;
    }
}
