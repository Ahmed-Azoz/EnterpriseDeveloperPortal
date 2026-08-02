using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetAllSettings;

public record GetAllSettingsQuery : IRequest<IReadOnlyList<SettingDto>>;
