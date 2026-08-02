using System.Reflection;
using EnterpriseDeveloperPortal.Application.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseDeveloperPortal.Application;

/// <summary>
/// Extension methods that register all Application layer services with the DI container.
/// Call <see cref="AddApplication"/> from each host project's <c>Program.cs</c> / startup.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers MediatR (handlers, pipeline behaviors), FluentValidation validators, and the
    /// <see cref="ValidationBehavior{TRequest,TResponse}"/> and <see cref="LoggingBehavior{TRequest,TResponse}"/>
    /// pipeline behaviors for all types in the Application assembly.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));

        return services;
    }
}
