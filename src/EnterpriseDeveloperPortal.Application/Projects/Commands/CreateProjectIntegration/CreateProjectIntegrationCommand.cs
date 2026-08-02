using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProjectIntegration;

public record CreateProjectIntegrationCommand(Guid ProjectId, string IntegrationType, string? ConfigurationJson) : IRequest<Result<ProjectIntegrationDto>>;
