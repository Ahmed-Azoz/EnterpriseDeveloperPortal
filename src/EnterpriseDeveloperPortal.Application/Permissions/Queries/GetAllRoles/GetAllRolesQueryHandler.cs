using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;

/// <summary>Handles <see cref="GetAllRolesQuery"/> by loading all non-deleted roles and projecting them to <see cref="RoleDto"/> objects.</summary>
public class GetAllRolesQueryHandler : IRequestHandler<GetAllRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IRoleRepository _repository;

    public GetAllRolesQueryHandler(IRoleRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetAllAsync(cancellationToken);
        return list
            .Select(r => new RoleDto { Id = r.Id, Name = r.Name, Description = r.Description })
            .ToList()
            .AsReadOnly();
    }
}
