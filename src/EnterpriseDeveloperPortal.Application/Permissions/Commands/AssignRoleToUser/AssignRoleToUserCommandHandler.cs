using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignRoleToUser;

/// <summary>
/// Handles <see cref="AssignRoleToUserCommand"/> by validating that both the user and role
/// exist, then creating the join row (skipping if it already exists).
/// </summary>
public class AssignRoleToUserCommandHandler : IRequestHandler<AssignRoleToUserCommand, Result>
{
    private readonly IUserLookupService _users;
    private readonly IRoleRepository _roles;
    private readonly IUserRoleRepository _userRoles;
    private readonly IUnitOfWork _unitOfWork;

    public AssignRoleToUserCommandHandler(
        IUserLookupService users,
        IRoleRepository roles,
        IUserRoleRepository userRoles,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _roles = roles;
        _userRoles = userRoles;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignRoleToUserCommand request, CancellationToken cancellationToken)
    {
        if (!await _users.ExistsAsync(request.UserId, cancellationToken))
            return Result.Failure($"User '{request.UserId}' was not found.");

        var role = await _roles.GetByIdReadOnlyAsync(request.RoleId, cancellationToken);
        if (role is null)
            return Result.Failure($"Role '{request.RoleId}' was not found.");

        if (await _userRoles.ExistsAsync(request.UserId, request.RoleId, cancellationToken))
            return Result.Success(); // Already assigned — idempotent.

        await _userRoles.AssignAsync(request.UserId, request.RoleId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
