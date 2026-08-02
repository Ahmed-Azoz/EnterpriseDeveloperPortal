using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.DeleteSetting;

public record DeleteSettingCommand(Guid Id) : IRequest<Result>;
