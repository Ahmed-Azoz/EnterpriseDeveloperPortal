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

        // repositories and unit of work
        services.AddScoped(typeof(Infrastructure.Persistence.Interfaces.IGenericRepository<,>), typeof(Infrastructure.Persistence.Repositories.GenericRepository<,>));
        services.AddScoped<ApplicationDbContext>();
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork, Infrastructure.Persistence.UnitOfWork.UnitOfWork>();

        // module repositories
        services.AddScoped<Application.Projects.Interfaces.ICategoryRepository, Infrastructure.Persistence.Repositories.CategoryRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectRepository, Infrastructure.Persistence.Repositories.ProjectRepository>();
        services.AddScoped<Application.Projects.Interfaces.IProjectIntegrationRepository, Infrastructure.Persistence.Repositories.ProjectIntegrationRepository>();
        // Permissions
        services.AddScoped<Application.Permissions.Interfaces.IRoleRepository, Infrastructure.Persistence.Repositories.RoleRepository>();
        services.AddScoped<Application.Permissions.Interfaces.IPermissionRepository, Infrastructure.Persistence.Repositories.PermissionRepository>();
        // Explorer
        services.AddScoped<EnterpriseDeveloperPortal.Application.Explorer.IDynamicQueryService, EnterpriseDeveloperPortal.Infrastructure.Explorer.DynamicQueryService>();
        // API Explorer
        services.AddHttpClient<EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.ISwaggerReader, EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader>();
        services.AddScoped<EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.IApiExecutionService, EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.ApiExecutionService>();
        services.AddMemoryCache();
        // Auditing
        services.AddScoped<EnterpriseDeveloperPortal.Application.Auditing.Interfaces.IAuditRepository, EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories.AuditRepository>();
        services.AddScoped<EnterpriseDeveloperPortal.Application.Auditing.Services.AuditService>();
        // Administration
        services.AddScoped<Application.Administration.Interfaces.ISettingRepository, Infrastructure.Persistence.Repositories.SettingRepository>();
        // Register Web-related convenience services if a web project is present
        services.AddSingleton<Microsoft.AspNetCore.Http.IHttpContextAccessor, Microsoft.AspNetCore.Http.HttpContextAccessor>();
        // register concrete repository types for direct resolution
        services.AddScoped<Infrastructure.Persistence.Repositories.CategoryRepository>();
        services.AddScoped<Infrastructure.Persistence.Repositories.ProjectRepository>();

        // health checks
        services.AddHealthChecks()
            .AddSqlServer(connectionString, name: "sqlserver", tags: new[] { "db", "sql", "sqlserver" })
            .AddDbContextCheck<ApplicationDbContext>("dbcontext", tags: new[] { "db", "efcore" });

        return services;
    }
}
