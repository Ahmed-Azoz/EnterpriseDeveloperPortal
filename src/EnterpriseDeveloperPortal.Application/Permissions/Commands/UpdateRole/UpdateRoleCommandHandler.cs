using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdateRole;

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, Result>
{
    private readonly IRoleRepository _repository;
    private readonly IProjectRepository _projects;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateRoleCommandHandler(IRoleRepository repository, IProjectRepository projects, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _projects = projects;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (existing is null)
            return Result.Failure($"Role '{request.Id}' was not found.");

        if (request.ProjectId.HasValue)
        {
            var project = await _projects.GetDomainByIdReadOnlyAsync(request.ProjectId.Value, cancellationToken);
            if (project is null)
                return Result.Failure($"Project '{request.ProjectId}' was not found.");
        }

        if (await _repository.ExistsDuplicateNameAsync(request.ProjectId, request.Name, excludeId: request.Id, cancellationToken))
            return Result.Failure("A role with this name already exists for the selected project.");

        existing.ProjectId   = request.ProjectId;
        existing.Name        = request.Name;
        existing.Description = request.Description;

        await _repository.UpdateAsync(existing, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
