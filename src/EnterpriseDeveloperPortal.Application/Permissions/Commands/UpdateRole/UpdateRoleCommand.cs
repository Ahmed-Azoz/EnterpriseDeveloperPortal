using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;

public record UpdateRoleCommand(Guid Id, string Name, string? Description) : IRequest<Result>;
