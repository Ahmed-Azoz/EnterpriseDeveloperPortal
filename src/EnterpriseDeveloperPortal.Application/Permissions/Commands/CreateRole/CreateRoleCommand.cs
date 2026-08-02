using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;

/// <summary>
/// Command that creates a new authorization role.
/// Returns a <see cref="Result{T}"/> carrying the created <see cref="RoleDto"/> on success.
/// </summary>
/// <param name="Name">The display name of the role (e.g. <c>"Developer"</c>).</param>
/// <param name="Description">An optional human-readable description of the role's purpose.</param>
public record CreateRoleCommand(string Name, string? Description) : IRequest<Result<RoleDto>>;
