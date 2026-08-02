using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateProject;

/// <summary>
/// Command that updates an existing project's mutable fields.
/// Returns a failed <see cref="Result"/> with a 404-style error if the project does not exist.
/// </summary>
/// <param name="Id">The primary key of the project to update.</param>
/// <param name="Name">The new display name.</param>
/// <param name="Description">The new optional description.</param>
/// <param name="CategoryId">The new category assignment.</param>
public record UpdateProjectCommand(Guid Id, string Name, string? Description, Guid CategoryId) : IRequest<Result>;
