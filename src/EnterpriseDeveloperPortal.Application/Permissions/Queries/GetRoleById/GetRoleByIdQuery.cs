using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleById;

/// <summary>
/// Query that returns a single authorization role by its primary key,
/// or <see langword="null"/> if no matching role exists.
/// </summary>
/// <param name="Id">The primary key of the role to retrieve.</param>
public record GetRoleByIdQuery(Guid Id) : IRequest<RoleDto?>;
