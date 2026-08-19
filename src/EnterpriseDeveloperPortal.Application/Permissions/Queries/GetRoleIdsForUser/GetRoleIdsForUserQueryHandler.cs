using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleIdsForUser;

/// <summary>Handles <see cref="GetRoleIdsForUserQuery"/> via <see cref="IUserRoleRepository"/>.</summary>
public class GetRoleIdsForUserQueryHandler : IRequestHandler<GetRoleIdsForUserQuery, IReadOnlyList<Guid>>
{
    private readonly IUserRoleRepository _userRoles;

    public GetRoleIdsForUserQueryHandler(IUserRoleRepository userRoles)
    {
        _userRoles = userRoles;
    }

    public Task<IReadOnlyList<Guid>> Handle(GetRoleIdsForUserQuery request, CancellationToken cancellationToken)
        => _userRoles.GetRoleIdsForUserAsync(request.UserId, cancellationToken);
}
