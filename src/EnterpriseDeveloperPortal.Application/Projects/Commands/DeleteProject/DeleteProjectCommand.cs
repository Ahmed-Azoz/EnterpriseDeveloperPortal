using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteProject;

/// <summary>
/// Command that soft-deletes a project by its ID.
/// Returns a failed <see cref="Result"/> with a 404-style error if the project does not exist.
/// </summary>
/// <param name="Id">The primary key of the project to delete.</param>
public record DeleteProjectCommand(Guid Id) : IRequest<Result>;
