using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetAllSettings;

/// <summary>Handles <see cref="GetAllSettingsQuery"/> by loading all non-deleted settings and projecting them to <see cref="SettingDto"/> objects.</summary>
public class GetAllSettingsQueryHandler : IRequestHandler<GetAllSettingsQuery, IReadOnlyList<SettingDto>>
{
    private readonly ISettingRepository _repo;

    public GetAllSettingsQueryHandler(ISettingRepository repo)
    {
        _repo = repo;
    }

    public async Task<IReadOnlyList<SettingDto>> Handle(GetAllSettingsQuery request, CancellationToken cancellationToken)
    {
        var list = await _repo.GetAllAsync(cancellationToken);
        return list
            .Select(s => new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Description = s.Description })
            .ToList()
            .AsReadOnly();
    }
}
