using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetProjectPermissions;

/// <summary>
/// Query that returns all permission entries scoped to the specified project.
/// The filter is applied server-side.
/// </summary>
/// <param name="ProjectId">The ID of the project whose permissions to return.</param>
public record GetProjectPermissionsQuery(Guid ProjectId) : IRequest<IReadOnlyList<PermissionDto>>;
