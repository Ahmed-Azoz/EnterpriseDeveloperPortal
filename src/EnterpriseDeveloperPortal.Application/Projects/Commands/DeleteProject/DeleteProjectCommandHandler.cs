using MediatR;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteProject;

/// <summary>Handles <see cref="DeleteProjectCommand"/> by soft-deleting the identified project. Returns a failure result if the project is not found.</summary>
public class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand, Result>
{
    private readonly IProjectRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteProjectCommandHandler(IProjectRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetDomainByIdAsync(request.Id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Project '{request.Id}' was not found.");

        await _repository.RemoveDomainAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
