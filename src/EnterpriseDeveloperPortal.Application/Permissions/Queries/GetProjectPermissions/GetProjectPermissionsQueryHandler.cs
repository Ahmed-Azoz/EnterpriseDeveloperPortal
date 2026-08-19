using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;

/// <summary>Handles <see cref="GetProjectPermissionsQuery"/> by loading all permissions scoped to the specified project using a server-side filter.</summary>
public class GetProjectPermissionsQueryHandler : IRequestHandler<GetProjectPermissionsQuery, IReadOnlyList<PermissionDto>>
{
    private readonly IPermissionRepository _repository;

    public GetProjectPermissionsQueryHandler(IPermissionRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<PermissionDto>> Handle(GetProjectPermissionsQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetForProjectAsync(request.ProjectId, cancellationToken);
        return list
            .Select(p => new PermissionDto
            {
                Id                 = p.Id,
                SubjectUserId      = p.SubjectUserId,
                ProjectId          = p.ProjectId,
                ResourceId         = p.ResourceId,
                ResourceType       = p.ResourceType,
                ResourceIdentifier = p.ResourceIdentifier,
                Action             = p.Action,
                Effect             = (int)p.Effect,
                Priority           = p.Priority,
                Description        = p.Description
            })
            .ToList()
            .AsReadOnly();
    }
}
