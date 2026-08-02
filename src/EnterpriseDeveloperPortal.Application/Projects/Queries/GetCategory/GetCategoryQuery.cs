using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetCategory;

public record GetCategoryQuery(Guid Id) : IRequest<Result<CategoryDto>>;
