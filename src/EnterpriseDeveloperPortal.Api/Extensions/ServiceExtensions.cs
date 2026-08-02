using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;

namespace EnterpriseDeveloperPortal.Api.Extensions;

public static class ServiceExtensions
{
    // High-level aggregator for API-related services to avoid duplicate extension methods
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        // Configure API versioning and Swagger using the dedicated extension classes
        services.AddApiVersioningConfiguration();
        services.AddSwaggerConfiguration();

        return services;
    }

    public static IApplicationBuilder UseApiServices(this IApplicationBuilder app)
    {
        // Use Swagger UI and other API middleware
        app.UseSwaggerConfiguration();
        return app;
    }
}
