using FluentValidation;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateCategory;

namespace EnterpriseDeveloperPortal.Application.Projects.Validators;

public class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
