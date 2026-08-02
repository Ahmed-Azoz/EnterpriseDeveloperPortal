using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Administration.Commands.DeleteSetting;

/// <summary>
/// Command that soft-deletes a system configuration setting by its ID.
/// Returns a <see cref="Result"/> indicating success or failure.
/// </summary>
/// <param name="Id">The primary key of the setting to delete.</param>
public record DeleteSettingCommand(Guid Id) : IRequest<Result>;
