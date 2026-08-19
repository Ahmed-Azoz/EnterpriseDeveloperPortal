using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreateRole;

/// <summary>Handles <see cref="CreateRoleCommand"/> by persisting a new authorization role and returning the created <see cref="RoleDto"/>.</summary>
public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, Result<RoleDto>>
{
    private readonly IRoleRepository _repository;
    private readonly IProjectRepository _projects;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreateRoleCommandHandler(
        IRoleRepository repository,
        IProjectRepository projects,
        EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _projects = projects;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<RoleDto>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        // Every new role created through the redesigned Permissions UI must belong to exactly
        // one project. A null ProjectId is reserved for pre-existing legacy/global roles created
        // before Priority 9 and must not be produced by new Create requests.
        if (!request.ProjectId.HasValue)
            return Result<RoleDto>.Failure("A project must be selected when creating a role.");

        var project = await _projects.GetDomainByIdReadOnlyAsync(request.ProjectId.Value, cancellationToken);
        if (project is null)
            return Result<RoleDto>.Failure($"Project '{request.ProjectId}' was not found.");

        if (await _repository.ExistsDuplicateNameAsync(request.ProjectId, request.Name, excludeId: null, cancellationToken))
            return Result<RoleDto>.Failure("A role with this name already exists for the selected project.");

        var role = new EnterpriseDeveloperPortal.Domain.Entities.Role
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            Name = request.Name,
            Description = request.Description
        };
        await _repository.AddAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new RoleDto { Id = role.Id, ProjectId = role.ProjectId, Name = role.Name, Description = role.Description };
        return Result<RoleDto>.Success(dto);
    }
}
