using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToUser;

/// <summary>
/// Handles <see cref="AssignPermissionToUserCommand"/> by validating that both the user and
/// permission exist, then creating the direct grant row (skipping if it already exists).
/// </summary>
public class AssignPermissionToUserCommandHandler : IRequestHandler<AssignPermissionToUserCommand, Result>
{
    private readonly IUserLookupService _users;
    private readonly IPermissionRepository _permissions;
    private readonly IPermissionAssignmentRepository _assignments;
    private readonly IUnitOfWork _unitOfWork;

    public AssignPermissionToUserCommandHandler(
        IUserLookupService users,
        IPermissionRepository permissions,
        IPermissionAssignmentRepository assignments,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _permissions = permissions;
        _assignments = assignments;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignPermissionToUserCommand request, CancellationToken cancellationToken)
    {
        if (!await _users.ExistsAsync(request.SubjectUserId, cancellationToken))
            return Result.Failure($"User '{request.SubjectUserId}' was not found.");

        var permission = await _permissions.GetByIdAsync(request.PermissionId, cancellationToken);
        if (permission is null)
            return Result.Failure($"Permission '{request.PermissionId}' was not found.");

        if (await _assignments.ExistsAsync(request.SubjectUserId, request.PermissionId, cancellationToken))
            return Result.Success(); // Already assigned — idempotent.

        await _assignments.AssignAsync(request.SubjectUserId, request.PermissionId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
