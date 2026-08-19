using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Exceptions;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreatePermission;

/// <summary>Handles <see cref="CreatePermissionCommand"/> by persisting a new permission entry and returning the created <see cref="PermissionDto"/>.</summary>
public class CreatePermissionCommandHandler : IRequestHandler<CreatePermissionCommand, Result<PermissionDto>>
{
    private readonly IPermissionRepository _repository;
    private readonly IUserLookupService _users;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreatePermissionCommandHandler(
        IPermissionRepository repository,
        IUserLookupService users,
        EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _users = users;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PermissionDto>> Handle(CreatePermissionCommand request, CancellationToken cancellationToken)
    {
        if (request.SubjectUserId.HasValue)
        {
            if (!await _users.ExistsAsync(request.SubjectUserId.Value, cancellationToken))
                return Result<PermissionDto>.Failure($"User '{request.SubjectUserId}' was not found.");

            if (await _repository.ExistsDuplicateAsync(
                    request.SubjectUserId.Value, request.ProjectId, request.ResourceType,
                    request.ResourceIdentifier, request.Action, excludeId: null, cancellationToken))
            {
                return Result<PermissionDto>.Failure(
                    "Permission already exists for this user, project, table and action.");
            }
        }

        var permission = new EnterpriseDeveloperPortal.Domain.Entities.Permission
        {
            Id = Guid.NewGuid(),
            SubjectUserId = request.SubjectUserId,
            ProjectId = request.ProjectId,
            ResourceId = request.ResourceId,
            ResourceType = request.ResourceType,
            ResourceIdentifier = request.ResourceIdentifier,
            Action = request.Action,
            Effect = request.Effect,
            Priority = request.Priority,
            Description = request.Description
        };

        try
        {
            await _repository.AddAsync(permission, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateException) when (request.SubjectUserId.HasValue)
        {
            // Defense in depth: race condition caught by the DB unique index.
            return Result<PermissionDto>.Failure(
                "Permission already exists for this user, project, table and action.");
        }

        var dto = new PermissionDto
        {
            Id = permission.Id,
            SubjectUserId = permission.SubjectUserId,
            ProjectId = permission.ProjectId,
            ResourceId = permission.ResourceId,
            ResourceType = permission.ResourceType,
            ResourceIdentifier = permission.ResourceIdentifier,
            Action = permission.Action,
            Effect = (int)permission.Effect,
            Priority = permission.Priority,
            Description = permission.Description
        };
        return Result<PermissionDto>.Success(dto);
    }
}
