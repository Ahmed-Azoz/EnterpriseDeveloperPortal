using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateCategory;

/// <summary>
/// Command that updates an existing project category's mutable fields.
/// Returns a failed <see cref="Result"/> with a 404-style error if the category does not exist.
/// </summary>
/// <param name="Id">The primary key of the category to update.</param>
/// <param name="Name">The new display name.</param>
/// <param name="Description">The new optional description.</param>
public record UpdateCategoryCommand(Guid Id, string Name, string? Description) : IRequest<Result>;
