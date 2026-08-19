using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;

/// <summary>Handles <see cref="GetAllRolesQuery"/> by loading all non-deleted roles and projecting them to <see cref="RoleDto"/> objects.</summary>
public class GetAllRolesQueryHandler : IRequestHandler<GetAllRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IRoleRepository _repository;
    private readonly IProjectRepository _projects;

    public GetAllRolesQueryHandler(IRoleRepository repository, IProjectRepository projects)
    {
        _repository = repository;
        _projects = projects;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetAllAsync(cancellationToken);
        var projects = await _projects.GetAllDomainAsync(cancellationToken);
        var projectNames = projects.ToDictionary(p => p.Id, p => p.Name);

        return list
            .Select(r => new RoleDto
            {
                Id = r.Id,
                ProjectId = r.ProjectId,
                ProjectName = r.ProjectId.HasValue && projectNames.TryGetValue(r.ProjectId.Value, out var name) ? name : null,
                Name = r.Name,
                Description = r.Description
            })
            .ToList()
            .AsReadOnly();
    }
}
