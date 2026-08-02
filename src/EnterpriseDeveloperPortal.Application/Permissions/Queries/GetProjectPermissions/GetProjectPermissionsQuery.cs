using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;

public record GetProjectPermissionsQuery(Guid ProjectId) : IRequest<IReadOnlyList<PermissionDto>>;
