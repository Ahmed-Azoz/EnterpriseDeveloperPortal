using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategories;

public record GetCategoriesQuery() : IRequest<Result<IReadOnlyList<CategoryDto>>>;
