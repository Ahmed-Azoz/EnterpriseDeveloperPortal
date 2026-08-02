using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;

public record GetProjectIntegrationsQuery(Guid ProjectId) : IRequest<Result<IReadOnlyList<ProjectIntegrationDto>>>;
