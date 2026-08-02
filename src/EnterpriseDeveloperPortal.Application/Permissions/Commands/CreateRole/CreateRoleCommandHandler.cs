using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;

/// <summary>Handles <see cref="CreateRoleCommand"/> by persisting a new authorization role and returning the created <see cref="RoleDto"/>.</summary>
public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, Result<RoleDto>>
{
    private readonly IRoleRepository _repository;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreateRoleCommandHandler(IRoleRepository repository, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<RoleDto>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = new EnterpriseDeveloperPortal.Domain.Entities.Role { Id = Guid.NewGuid(), Name = request.Name, Description = request.Description };
        await _repository.AddAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new RoleDto { Id = role.Id, Name = role.Name, Description = role.Description };
        return Result<RoleDto>.Success(dto);
    }
}
