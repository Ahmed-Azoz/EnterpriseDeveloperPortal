using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.DeleteCategory;

/// <summary>
/// Command that soft-deletes a project category by its ID.
/// Returns a failed <see cref="Result"/> with a 404-style error if the category does not exist.
/// </summary>
/// <param name="Id">The primary key of the category to delete.</param>
public record DeleteCategoryCommand(Guid Id) : IRequest<Result>;
