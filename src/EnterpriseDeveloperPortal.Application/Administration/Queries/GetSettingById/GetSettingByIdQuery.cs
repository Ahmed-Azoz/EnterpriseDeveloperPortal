using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetSettingById;

public record GetSettingByIdQuery(Guid Id) : IRequest<SettingDto?>;
