using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.UpdateSetting;

/// <summary>
/// Command that updates an existing system configuration setting.
/// Returns a <see cref="Result"/> indicating success or failure.
/// </summary>
/// <param name="Id">The primary key of the setting to update.</param>
/// <param name="Key">The new key value.</param>
/// <param name="Value">The new value.</param>
/// <param name="Description">The new optional description.</param>
public record UpdateSettingCommand(Guid Id, string Key, string Value, string? Description) : IRequest<Result>;
