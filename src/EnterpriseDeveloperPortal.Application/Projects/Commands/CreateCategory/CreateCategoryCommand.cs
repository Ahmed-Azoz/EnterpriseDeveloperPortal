using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;

/// <summary>
/// Command that creates a new project category.
/// Returns a <see cref="Result{T}"/> carrying the created <see cref="CategoryDto"/> on success.
/// </summary>
/// <param name="Name">The display name for the new category.</param>
/// <param name="Description">An optional human-readable description of the category.</param>
public record CreateCategoryCommand(string Name, string? Description) : IRequest<Result<CategoryDto>>;
