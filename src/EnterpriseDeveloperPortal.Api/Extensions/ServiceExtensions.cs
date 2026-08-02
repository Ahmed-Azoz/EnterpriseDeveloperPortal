using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseDeveloperPortal.Api.Extensions;

public static class ServiceExtensions
{
    /// <summary>
    /// High-level aggregator — registers API versioning and Swagger in one call.
    /// </summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddApiVersioningConfiguration();
        services.AddSwaggerConfiguration();

        return services;
    }
}
