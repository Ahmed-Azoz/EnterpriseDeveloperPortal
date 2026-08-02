using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProjectIntegration;

/// <summary>
/// Command that creates a new integration record for an existing project.
/// Returns a <see cref="Result{T}"/> carrying the created <see cref="ProjectIntegrationDto"/> on success,
/// or a 404-style error if the target project does not exist.
/// </summary>
/// <param name="ProjectId">The ID of the project to attach this integration to.</param>
/// <param name="IntegrationType">The integration type identifier (e.g. <c>"GitHub"</c>).</param>
/// <param name="ConfigurationJson">Optional JSON blob containing connection-specific configuration.</param>
public record CreateProjectIntegrationCommand(Guid ProjectId, string IntegrationType, string? ConfigurationJson) : IRequest<Result<ProjectIntegrationDto>>;
