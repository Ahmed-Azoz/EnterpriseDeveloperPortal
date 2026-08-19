using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;

public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleDto?>
{
    private readonly IRoleRepository _repository;
    private readonly IProjectRepository _projects;

    public GetRoleByIdQueryHandler(IRoleRepository repository, IProjectRepository projects)
    {
        _repository = repository;
        _projects = projects;
    }

    /// <summary>
    /// Uses the untracked read-only lookup to avoid change-tracker overhead;
    /// this handler never writes to the database.
    /// </summary>
    public async Task<RoleDto?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await _repository.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        if (role is null) return null;

        string? projectName = null;
        if (role.ProjectId.HasValue)
        {
            var project = await _projects.GetDomainByIdReadOnlyAsync(role.ProjectId.Value, cancellationToken);
            projectName = project?.Name;
        }

        return new RoleDto { Id = role.Id, ProjectId = role.ProjectId, ProjectName = projectName, Name = role.Name, Description = role.Description };
    }
}
