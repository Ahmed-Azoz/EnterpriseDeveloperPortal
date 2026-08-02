using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateProject;

/// <summary>Handles <see cref="UpdateProjectCommand"/> by updating the name, description, and category of an existing project.</summary>
public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand, Result>
{
    private readonly IProjectRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProjectCommandHandler(IProjectRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetDomainByIdAsync(request.Id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Project '{request.Id}' was not found.");

        entity.Name        = request.Name;
        entity.Description = request.Description;
        entity.CategoryId  = request.CategoryId;

        await _repository.UpdateDomainAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
