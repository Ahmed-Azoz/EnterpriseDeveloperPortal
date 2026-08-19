using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Exceptions;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdatePermission;

/// <summary>Handles <see cref="UpdatePermissionCommand"/> by persisting changes to an existing permission entry.</summary>
public class UpdatePermissionCommandHandler : IRequestHandler<UpdatePermissionCommand, Result>
{
    private readonly IPermissionRepository _repository;
    private readonly IUserLookupService _users;
    private readonly IUnitOfWork _unitOfWork;

    public UpdatePermissionCommandHandler(IPermissionRepository repository, IUserLookupService users, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _users = users;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdatePermissionCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (existing is null)
            return Result.Failure($"Permission '{request.Id}' was not found.");

        if (request.SubjectUserId.HasValue)
        {
            if (!await _users.ExistsAsync(request.SubjectUserId.Value, cancellationToken))
                return Result.Failure($"User '{request.SubjectUserId}' was not found.");

            if (await _repository.ExistsDuplicateAsync(
                    request.SubjectUserId.Value, request.ProjectId, request.ResourceType,
                    request.ResourceIdentifier, request.Action, excludeId: request.Id, cancellationToken))
            {
                return Result.Failure("Permission already exists for this user, project, table and action.");
            }
        }

        existing.SubjectUserId = request.SubjectUserId;
        existing.ProjectId = request.ProjectId;
        existing.ResourceId = request.ResourceId;
        existing.ResourceType = request.ResourceType;
        existing.ResourceIdentifier = request.ResourceIdentifier;
        existing.Action = request.Action;
        existing.Effect = request.Effect;
        existing.Priority = request.Priority;
        existing.Description = request.Description;

        try
        {
            await _repository.UpdateAsync(existing, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateException) when (request.SubjectUserId.HasValue)
        {
            return Result.Failure("Permission already exists for this user, project, table and action.");
        }

        return Result.Success();
    }
}
