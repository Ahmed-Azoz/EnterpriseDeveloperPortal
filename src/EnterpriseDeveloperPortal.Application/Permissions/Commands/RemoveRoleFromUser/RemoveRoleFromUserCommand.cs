using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.RemoveRoleFromUser;

/// <summary>
/// Command that revokes a project-scoped role from a user by removing the <c>cfg.UserRoles</c> row.
/// </summary>
/// <param name="UserId">The Identity user losing the role.</param>
/// <param name="RoleId">The role being revoked.</param>
public record RemoveRoleFromUserCommand(Guid UserId, Guid RoleId) : IRequest<Result>;
