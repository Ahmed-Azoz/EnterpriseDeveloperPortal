using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;

/// <summary>
/// Query that returns all non-deleted projects as an unordered list of <see cref="ProjectDto"/> objects.
/// For large data sets, consider adding pagination parameters to this query.
/// </summary>
public record GetAllProjectsQuery() : IRequest<IReadOnlyList<ProjectDto>>;
