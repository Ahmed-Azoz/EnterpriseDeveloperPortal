using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;

public record GetRoleByIdQuery(Guid Id) : IRequest<RoleDto?>;
