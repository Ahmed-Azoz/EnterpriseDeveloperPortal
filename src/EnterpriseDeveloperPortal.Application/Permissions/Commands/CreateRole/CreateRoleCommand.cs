using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;

public record CreateRoleCommand(string Name, string? Description) : IRequest<Result<RoleDto>>;
