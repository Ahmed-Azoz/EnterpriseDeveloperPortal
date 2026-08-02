using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategory;

/// <summary>
/// Query that returns a single project category by its primary key wrapped in a <see cref="Result{T}"/>,
/// or a failure result if no matching category is found.
/// </summary>
/// <param name="Id">The primary key of the category to retrieve.</param>
public record GetCategoryQuery(Guid Id) : IRequest<Result<CategoryDto>>;
