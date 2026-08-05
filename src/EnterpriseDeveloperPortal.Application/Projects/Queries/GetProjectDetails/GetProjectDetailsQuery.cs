using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectDetails;

/// <summary>Returns the full project details including both environments and their sub-entities.</summary>
public record GetProjectDetailsQuery(Guid ProjectId) : IRequest<ProjectDetailsDto?>;
