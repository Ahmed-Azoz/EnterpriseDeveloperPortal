using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;

/// <summary>
/// Command that creates a new project and returns the created <see cref="ProjectDto"/>.
/// Unlike most commands, this handler returns the DTO directly rather than a
/// <c>Result</c> wrapper because project creation is not expected to fail under normal conditions.
/// </summary>
/// <param name="Name">The display name for the new project.</param>
/// <param name="Description">An optional human-readable description of the project.</param>
/// <param name="CategoryId">The ID of the category this project belongs to.</param>
public record CreateProjectCommand(string Name, string? Description, Guid CategoryId) : IRequest<ProjectDto>;
