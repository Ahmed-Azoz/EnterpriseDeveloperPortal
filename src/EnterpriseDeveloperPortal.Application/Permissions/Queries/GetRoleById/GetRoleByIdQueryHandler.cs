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

    /// <summary>
    /// Uses the untracked read-only lookup to avoid change-tracker overhead;
    /// this handler never writes to the database.
    /// </summary>
    public async Task<RoleDto?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await _repository.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        if (role is null) return null;
        return new RoleDto { Id = role.Id, Name = role.Name, Description = role.Description };
    }
}
