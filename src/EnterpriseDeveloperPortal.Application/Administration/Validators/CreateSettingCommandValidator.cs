using FluentValidation;
using EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;

namespace EnterpriseDeveloperPortal.Application.Administration.Validators;

public class CreateSettingCommandValidator : AbstractValidator<CreateSettingCommand>
{
    public CreateSettingCommandValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Value).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
