using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;

/// <summary>
/// Query that returns all non-deleted project categories wrapped in a <see cref="Result{T}"/>.
/// The result is wrapped (rather than returned directly) so callers can distinguish between
/// an empty list and a repository failure.
/// </summary>
public record GetCategoriesQuery() : IRequest<Result<IReadOnlyList<CategoryDto>>>;
