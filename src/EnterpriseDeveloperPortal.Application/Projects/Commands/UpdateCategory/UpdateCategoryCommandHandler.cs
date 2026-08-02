using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateCategory;

/// <summary>Handles <see cref="UpdateCategoryCommand"/> by updating the name and description of an existing category.</summary>
public class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, Result>
{
    private readonly ICategoryRepository _repository;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public UpdateCategoryCommandHandler(ICategoryRepository repository, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetDomainByIdAsync(request.Id, cancellationToken);
        if (existing == null)
            return Result.Failure("Category not found");

        existing.Name = request.Name;
        existing.Description = request.Description;

        await _repository.UpdateDomainAsync(existing, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
