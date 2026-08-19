using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToRole;

/// <summary>
/// Command that grants a permission to a role by creating a <c>cfg.RolePermissions</c> row.
/// Idempotent: assigning an already-assigned permission is a no-op success.
/// </summary>
/// <param name="RoleId">The role receiving the permission.</param>
/// <param name="PermissionId">The permission being granted.</param>
public record AssignPermissionToRoleCommand(Guid RoleId, Guid PermissionId) : IRequest<Result>;
