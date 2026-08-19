using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromRole;

/// <summary>Handles <see cref="RemovePermissionFromRoleCommand"/> by removing the role-permission join row, if present.</summary>
public class RemovePermissionFromRoleCommandHandler : IRequestHandler<RemovePermissionFromRoleCommand, Result>
{
    private readonly IRolePermissionRepository _rolePermissions;
    private readonly IUnitOfWork _unitOfWork;

    public RemovePermissionFromRoleCommandHandler(IRolePermissionRepository rolePermissions, IUnitOfWork unitOfWork)
    {
        _rolePermissions = rolePermissions;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemovePermissionFromRoleCommand request, CancellationToken cancellationToken)
    {
        await _rolePermissions.RemoveAsync(request.RoleId, request.PermissionId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
