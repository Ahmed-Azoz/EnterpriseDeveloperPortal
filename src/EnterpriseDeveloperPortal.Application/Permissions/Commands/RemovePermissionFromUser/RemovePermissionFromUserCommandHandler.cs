using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.RemovePermissionFromUser;

/// <summary>Handles <see cref="RemovePermissionFromUserCommand"/> by removing the direct grant row, if present.</summary>
public class RemovePermissionFromUserCommandHandler : IRequestHandler<RemovePermissionFromUserCommand, Result>
{
    private readonly IPermissionAssignmentRepository _assignments;
    private readonly IUnitOfWork _unitOfWork;

    public RemovePermissionFromUserCommandHandler(IPermissionAssignmentRepository assignments, IUnitOfWork unitOfWork)
    {
        _assignments = assignments;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemovePermissionFromUserCommand request, CancellationToken cancellationToken)
    {
        await _assignments.RemoveAsync(request.SubjectUserId, request.PermissionId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
