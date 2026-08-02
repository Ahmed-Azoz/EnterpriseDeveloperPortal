using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteCategory;

/// <summary>Handles <see cref="DeleteCategoryCommand"/> by soft-deleting the identified category. Returns a failure result if the category is not found.</summary>
public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, Result>
{
    private readonly ICategoryRepository _repository;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public DeleteCategoryCommandHandler(ICategoryRepository repository, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetDomainByIdAsync(request.Id, cancellationToken);
        if (existing == null)
            return Result.Failure("Category not found");

        await _repository.RemoveDomainAsync(existing, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
