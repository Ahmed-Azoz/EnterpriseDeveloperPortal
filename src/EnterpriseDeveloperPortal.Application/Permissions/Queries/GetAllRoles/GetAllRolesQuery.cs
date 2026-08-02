using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;

/// <summary>
/// Query that returns all non-deleted authorization roles as an unordered list of <see cref="RoleDto"/> objects.
/// </summary>
public record GetAllRolesQuery() : IRequest<IReadOnlyList<RoleDto>>;
