using FluentValidation;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;

namespace EnterpriseDeveloperPortal.Application.Projects.Validators;

/// <summary>FluentValidation validator for <see cref="CreateCategoryCommand"/>. Enforces required name and optional description length.</summary>
public class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
