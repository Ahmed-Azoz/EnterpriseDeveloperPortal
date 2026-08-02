using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateProject;

public record UpdateProjectCommand(Guid Id, string Name, string? Description, Guid CategoryId) : IRequest<Result>;
