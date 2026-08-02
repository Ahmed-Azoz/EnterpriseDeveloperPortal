using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;

/// <summary>Handles <see cref="CreateCategoryCommand"/> by persisting a new category and returning the created <see cref="CategoryDto"/>.</summary>
public class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    private readonly ICategoryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCategoryCommandHandler(ICategoryRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CategoryDto>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity = new EnterpriseDeveloperPortal.Domain.Entities.Category { Id = Guid.NewGuid(), Name = request.Name, Description = request.Description };

        await _repository.AddDomainAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new CategoryDto { Id = entity.Id, Name = entity.Name, Description = entity.Description };
        return Result<CategoryDto>.Success(dto);
    }
}
