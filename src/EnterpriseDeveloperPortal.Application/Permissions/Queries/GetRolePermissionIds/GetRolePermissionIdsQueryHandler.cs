using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRolePermissionIds;

/// <summary>Handles <see cref="GetRolePermissionIdsQuery"/> via <see cref="IRolePermissionRepository"/>.</summary>
public class GetRolePermissionIdsQueryHandler : IRequestHandler<GetRolePermissionIdsQuery, IReadOnlyList<Guid>>
{
    private readonly IRolePermissionRepository _rolePermissions;

    public GetRolePermissionIdsQueryHandler(IRolePermissionRepository rolePermissions)
    {
        _rolePermissions = rolePermissions;
    }

    public Task<IReadOnlyList<Guid>> Handle(GetRolePermissionIdsQuery request, CancellationToken cancellationToken)
        => _rolePermissions.GetPermissionIdsForRoleAsync(request.RoleId, cancellationToken);
}
