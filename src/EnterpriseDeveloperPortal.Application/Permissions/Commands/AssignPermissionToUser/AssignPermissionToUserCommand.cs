using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToUser;

/// <summary>
/// Command that directly grants a permission to a specific user, bypassing role membership,
/// by creating a <c>cfg.PermissionAssignments</c> row. Idempotent.
/// </summary>
/// <param name="SubjectUserId">The Identity user ID receiving the direct grant.</param>
/// <param name="PermissionId">The permission being granted.</param>
public record AssignPermissionToUserCommand(Guid SubjectUserId, Guid PermissionId) : IRequest<Result>;
