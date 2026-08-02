using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetSettingById;

/// <summary>
/// Query that returns a single configuration setting by its primary key,
/// or <see langword="null"/> if no matching setting exists.
/// </summary>
/// <param name="Id">The primary key of the setting to retrieve.</param>
public record GetSettingByIdQuery(Guid Id) : IRequest<SettingDto?>;
