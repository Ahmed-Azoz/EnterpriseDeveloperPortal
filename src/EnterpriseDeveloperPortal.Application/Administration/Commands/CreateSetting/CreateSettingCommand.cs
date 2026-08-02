using MediatR;
using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.CreateSetting;

/// <summary>
/// Command that creates a new system configuration setting.
/// Returns a <see cref="Result{T}"/> carrying the created <see cref="SettingDto"/> on success.
/// </summary>
/// <param name="Key">The unique key for the new setting (e.g. <c>"SmtpHost"</c>).</param>
/// <param name="Value">The initial value of the setting.</param>
/// <param name="Description">An optional human-readable description of the setting's purpose.</param>
public record CreateSettingCommand(string Key, string Value, string? Description) : IRequest<Result<SettingDto>>;
