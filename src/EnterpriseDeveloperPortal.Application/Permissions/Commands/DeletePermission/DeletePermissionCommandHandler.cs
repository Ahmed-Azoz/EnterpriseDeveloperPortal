using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.DeletePermission;

/// <summary>Handles <see cref="DeletePermissionCommand"/> by soft-removing the permission via the repository.</summary>
public class DeletePermissionCommandHandler : IRequestHandler<DeletePermissionCommand, Result>
{
    private readonly IPermissionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeletePermissionCommandHandler(IPermissionRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeletePermissionCommand request, CancellationToken cancellationToken)
    {
        var permission = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (permission is null)
            return Result.Failure("Permission not found.");

        await _repository.RemoveAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
