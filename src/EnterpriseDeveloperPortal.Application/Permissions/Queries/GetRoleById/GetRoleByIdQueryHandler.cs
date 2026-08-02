using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;

public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleDto?>
{
    private readonly IRoleRepository _repository;

    public GetRoleByIdQueryHandler(IRoleRepository repository)
    {
        _repository = repository;
    }

    public async Task<RoleDto?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (role is null) return null;
        return new RoleDto { Id = role.Id, Name = role.Name, Description = role.Description };
    }
}
