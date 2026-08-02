using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;

public record CreateCategoryCommand(string Name, string? Description) : IRequest<Result<CategoryDto>>;
