using MediatR;
using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;

public record CreateSettingCommand(string Key, string Value, string? Description) : IRequest<Result<SettingDto>>;
