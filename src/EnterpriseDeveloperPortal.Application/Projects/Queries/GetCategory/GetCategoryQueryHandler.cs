using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategory;

/// <summary>Handles <see cref="GetCategoryQuery"/> using an untracked read-only lookup to avoid change-tracker overhead.</summary>
public class GetCategoryQueryHandler : IRequestHandler<GetCategoryQuery, Result<CategoryDto>>
{
    private readonly ICategoryRepository _repository;

    public GetCategoryQueryHandler(ICategoryRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Uses the untracked read-only lookup to avoid change-tracker overhead;
    /// this handler never writes to the database.
    /// </summary>
    public async Task<Result<CategoryDto>> Handle(GetCategoryQuery request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetDomainByIdReadOnlyAsync(request.Id, cancellationToken);
        if (entity == null) return Result<CategoryDto>.Failure("Category not found");

        var dto = new CategoryDto { Id = entity.Id, Name = entity.Name, Description = entity.Description };
        return Result<CategoryDto>.Success(dto);
    }
}
