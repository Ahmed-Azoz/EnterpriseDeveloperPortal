using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.DeleteRole;

/// <summary>Soft-deletes the role with the specified identifier.</summary>
public record DeleteRoleCommand(Guid Id) : IRequest<Result>;
