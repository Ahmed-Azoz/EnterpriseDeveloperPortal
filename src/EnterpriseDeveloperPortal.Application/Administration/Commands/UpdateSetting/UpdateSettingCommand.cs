using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;

public record UpdateSettingCommand(Guid Id, string Key, string Value, string? Description) : IRequest<Result>;
