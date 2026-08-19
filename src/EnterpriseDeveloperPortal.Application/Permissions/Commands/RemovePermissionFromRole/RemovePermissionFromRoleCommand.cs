using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromRole;

/// <summary>Command that revokes a permission from a role by removing the <c>cfg.RolePermissions</c> row.</summary>
/// <param name="RoleId">The role losing the permission.</param>
/// <param name="PermissionId">The permission being revoked.</param>
public record RemovePermissionFromRoleCommand(Guid RoleId, Guid PermissionId) : IRequest<Result>;
