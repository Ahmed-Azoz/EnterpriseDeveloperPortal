using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreatePermission;

/// <summary>Handles <see cref="CreatePermissionCommand"/> by persisting a new permission entry and returning the created <see cref="PermissionDto"/>.</summary>
public class CreatePermissionCommandHandler : IRequestHandler<CreatePermissionCommand, Result<PermissionDto>>
{
    private readonly IPermissionRepository _repository;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreatePermissionCommandHandler(IPermissionRepository repository, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PermissionDto>> Handle(CreatePermissionCommand request, CancellationToken cancellationToken)
    {
        var permission = new EnterpriseDeveloperPortal.Domain.Entities.Permission
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            ResourceType = request.ResourceType,
            ResourceIdentifier = request.ResourceIdentifier,
            Action = request.Action,
            Description = request.Description
        };

        await _repository.AddAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new PermissionDto { Id = permission.Id, ProjectId = permission.ProjectId, ResourceType = permission.ResourceType, ResourceIdentifier = permission.ResourceIdentifier, Action = permission.Action, Description = permission.Description };
        return Result<PermissionDto>.Success(dto);
    }
}
