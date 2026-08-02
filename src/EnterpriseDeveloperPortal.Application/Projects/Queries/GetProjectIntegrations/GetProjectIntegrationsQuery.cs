using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;

/// <summary>
/// Query that returns all integrations associated with a specific project.
/// The filter is applied server-side; only matching rows are fetched from the database.
/// </summary>
/// <param name="ProjectId">The ID of the project whose integrations to retrieve.</param>
public record GetProjectIntegrationsQuery(Guid ProjectId) : IRequest<Result<IReadOnlyList<ProjectIntegrationDto>>>;
