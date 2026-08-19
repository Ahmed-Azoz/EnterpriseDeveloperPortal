using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectApiConfiguration;

/// <summary>
/// Saves (upserts) the API / Swagger configuration for one environment.
/// Pass <see langword="null"/> for <see cref="NewClientSecret"/> to keep the existing encrypted secret.
/// </summary>
public record SaveProjectApiConfigurationCommand(
    Guid    EnvironmentId,
    string? SwaggerUrl,
    string? TokenApiUrl,
    string? AuthenticationType,
    string? ClientId,
    string? NewClientSecret,        // null = keep existing; empty string = clear
    string? NewBearerToken,         // null = keep existing; empty string = clear
    string? BasicUsername,
    string? NewBasicPassword,       // null = keep existing; empty string = clear
    string? ApiKeyHeaderName,
    string? NewApiKey,              // null = keep existing; empty string = clear
    string? ApiVersion,
    int     TimeoutSeconds
) : IRequest<Result>;
