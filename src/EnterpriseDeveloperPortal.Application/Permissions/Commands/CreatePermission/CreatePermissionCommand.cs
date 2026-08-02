using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreatePermission;

public record CreatePermissionCommand(Guid? ProjectId, string ResourceType, string ResourceIdentifier, string Action, string? Description) : IRequest<Result<PermissionDto>>;
