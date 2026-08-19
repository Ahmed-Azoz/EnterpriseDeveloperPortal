using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;

/// <summary>
/// Command that updates the project scope, name and description of an existing authorization role.
/// Returns a failed <see cref="Result"/> with a 404-style error if the role does not exist.
/// </summary>
/// <param name="Id">The primary key of the role to update.</param>
/// <param name="ProjectId">The project this role is scoped to (null for legacy/global roles).</param>
/// <param name="Name">The new display name.</param>
/// <param name="Description">The new optional description.</param>
public record UpdateRoleCommand(Guid Id, Guid? ProjectId, string Name, string? Description) : IRequest<Result>;
