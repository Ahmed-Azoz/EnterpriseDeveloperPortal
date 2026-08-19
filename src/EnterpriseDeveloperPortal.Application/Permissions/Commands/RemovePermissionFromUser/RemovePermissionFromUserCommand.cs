using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromUser;

/// <summary>Command that revokes a direct user-permission grant by removing the <c>cfg.PermissionAssignments</c> row.</summary>
/// <param name="SubjectUserId">The Identity user ID losing the direct grant.</param>
/// <param name="PermissionId">The permission being revoked.</param>
public record RemovePermissionFromUserCommand(Guid SubjectUserId, Guid PermissionId) : IRequest<Result>;
