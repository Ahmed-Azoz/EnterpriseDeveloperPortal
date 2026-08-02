using FluentValidation;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;

namespace EnterpriseDeveloperPortal.Application.Projects.Validators;

/// <summary>FluentValidation validator for <see cref="CreateProjectCommand"/>. Enforces required name and valid category assignment.</summary>
public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.CategoryId).NotEmpty();
    }
}
