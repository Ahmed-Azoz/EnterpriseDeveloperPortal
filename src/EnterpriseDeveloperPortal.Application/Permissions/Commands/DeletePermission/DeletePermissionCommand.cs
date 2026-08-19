using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.DeletePermission;

/// <summary>Soft-deletes the permission with the specified identifier.</summary>
public record DeletePermissionCommand(Guid Id) : IRequest<Result>;
