using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;

/// <summary>
/// Query that returns a single project by its primary key, or <see langword="null"/> if not found.
/// </summary>
/// <param name="Id">The primary key of the project to retrieve.</param>
public record GetProjectQuery(Guid Id) : IRequest<ProjectDto?>;
