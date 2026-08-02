using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;

public record GetProjectQuery(Guid Id) : IRequest<ProjectDto?>;
