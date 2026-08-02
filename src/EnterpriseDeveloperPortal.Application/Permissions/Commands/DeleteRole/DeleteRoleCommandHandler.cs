using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.DeleteRole;

/// <summary>Handles <see cref="DeleteRoleCommand"/> by removing the role via the repository.</summary>
public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, Result>
{
    private readonly IRoleRepository _roles;
    private readonly IUnitOfWork     _unitOfWork;

    /// <summary>Initialises the handler with required dependencies.</summary>
    public DeleteRoleCommandHandler(IRoleRepository roles, IUnitOfWork unitOfWork)
    {
        _roles      = roles;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roles.GetByIdAsync(request.Id, cancellationToken);
        if (role is null)
            return Result.Failure("Role not found.");

        await _roles.RemoveAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
