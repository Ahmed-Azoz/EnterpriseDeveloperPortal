using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Builder;

namespace EnterpriseDeveloperPortal.Api.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "EnterpriseDeveloperPortal API",
                Version = "v1",
                Description = "Enterprise Developer Portal API - Modular Monolith / Clean Architecture"
            });

            // Enable annotations only if the package is available; keep safe fallback
            try
            {
                options.SchemaGeneratorOptions = options.SchemaGeneratorOptions; // no-op to reference options
            }
            catch
            {
                // ignored
            }
        });

        return services;
    }

    public static IApplicationBuilder UseSwaggerConfiguration(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "EnterpriseDeveloperPortal API v1");
            options.RoutePrefix = "swagger";
        });

        return app;
    }
}
