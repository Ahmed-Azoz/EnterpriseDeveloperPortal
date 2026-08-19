using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignRoleToUser;

/// <summary>
/// Command that grants a project-scoped role to a user by creating a <c>cfg.UserRoles</c> row.
/// Idempotent: assigning an already-assigned role is a no-op success.
/// </summary>
/// <param name="UserId">The Identity user receiving the role.</param>
/// <param name="RoleId">The role being granted.</param>
public record AssignRoleToUserCommand(Guid UserId, Guid RoleId) : IRequest<Result>;
