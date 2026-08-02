using FluentValidation;
using EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProjectIntegration;

namespace EnterpriseDeveloperPortal.Application.Projects.Validators;

public class CreateProjectIntegrationCommandValidator : AbstractValidator<CreateProjectIntegrationCommand>
{
    public CreateProjectIntegrationCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.IntegrationType).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ConfigurationJson).MaximumLength(4000);
    }
}
