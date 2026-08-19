using MediatR;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRolePermissionIds;

/// <summary>Query that returns the IDs of all permissions currently assigned to the given role.</summary>
/// <param name="RoleId">The role whose assigned permission IDs to return.</param>
public record GetRolePermissionIdsQuery(Guid RoleId) : IRequest<IReadOnlyList<Guid>>;
