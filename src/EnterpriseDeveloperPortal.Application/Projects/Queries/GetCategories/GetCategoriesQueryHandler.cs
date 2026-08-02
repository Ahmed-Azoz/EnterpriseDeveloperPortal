using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;

/// <summary>Handles <see cref="GetCategoriesQuery"/> by loading all non-deleted categories and returning them as <see cref="CategoryDto"/> objects wrapped in a <see cref="Result{T}"/>.</summary>
public class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
    private readonly ICategoryRepository _repository;

    public GetCategoriesQueryHandler(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<CategoryDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetAllDomainAsync(cancellationToken);
        var dtos = list.Select(c => new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description }).ToList().AsReadOnly();
        return Result<IReadOnlyList<CategoryDto>>.Success(dtos);
    }
}
