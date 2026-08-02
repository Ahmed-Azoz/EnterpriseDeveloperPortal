using FluentValidation;
using EnterpriseDeveloperPortal.Application.Projects.Commands.UpdateCategory;

namespace EnterpriseDeveloperPortal.Application.Projects.Validators;

/// <summary>FluentValidation validator for <see cref="UpdateCategoryCommand"/>. Enforces non-empty ID, required name, and description length.</summary>
public class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
