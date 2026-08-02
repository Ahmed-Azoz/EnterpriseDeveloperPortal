using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;

public record GetAllProjectsQuery() : IRequest<IReadOnlyList<ProjectDto>>;
