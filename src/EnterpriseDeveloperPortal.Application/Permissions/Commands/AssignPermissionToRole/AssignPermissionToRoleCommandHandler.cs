using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.AssignPermissionToRole;

/// <summary>
/// Handles <see cref="AssignPermissionToRoleCommand"/> by validating that both the role and
/// permission exist, then creating the join row (skipping if it already exists).
/// </summary>
public class AssignPermissionToRoleCommandHandler : IRequestHandler<AssignPermissionToRoleCommand, Result>
{
    private readonly IRoleRepository _roles;
    private readonly IPermissionRepository _permissions;
    private readonly IRolePermissionRepository _rolePermissions;
    private readonly IUnitOfWork _unitOfWork;

    public AssignPermissionToRoleCommandHandler(
        IRoleRepository roles,
        IPermissionRepository permissions,
        IRolePermissionRepository rolePermissions,
        IUnitOfWork unitOfWork)
    {
        _roles = roles;
        _permissions = permissions;
        _rolePermissions = rolePermissions;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignPermissionToRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roles.GetByIdReadOnlyAsync(request.RoleId, cancellationToken);
        if (role is null)
            return Result.Failure($"Role '{request.RoleId}' was not found.");

        var permission = await _permissions.GetByIdAsync(request.PermissionId, cancellationToken);
        if (permission is null)
            return Result.Failure($"Permission '{request.PermissionId}' was not found.");

        // Direct (per-user) permissions are granted to a single subject user and can never be
        // shared through a role — the permissions grid always renders them as "Direct" regardless
        // of any role link, so linking one to a role would silently do nothing observable.
        if (permission.SubjectUserId.HasValue)
            return Result.Failure("Direct user permissions cannot be assigned to a role.");

        // A project-scoped role can only receive permissions that belong to the same project.
        // Legacy/global roles (ProjectId == null) preserve pre-existing behavior and accept any permission.
        if (role.ProjectId.HasValue && permission.ProjectId != role.ProjectId)
            return Result.Failure("This permission does not belong to the role's project.");

        if (await _rolePermissions.ExistsAsync(request.RoleId, request.PermissionId, cancellationToken))
            return Result.Success(); // Already assigned — idempotent.

        await _rolePermissions.AssignAsync(request.RoleId, request.PermissionId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
