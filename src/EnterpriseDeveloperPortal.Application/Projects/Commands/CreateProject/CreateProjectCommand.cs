using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;

public record CreateProjectCommand(string Name, string? Description, Guid CategoryId) : IRequest<ProjectDto>;
