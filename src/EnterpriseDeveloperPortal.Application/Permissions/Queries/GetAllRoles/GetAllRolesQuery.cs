using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetAllRoles;

public record GetAllRolesQuery() : IRequest<IReadOnlyList<RoleDto>>;
