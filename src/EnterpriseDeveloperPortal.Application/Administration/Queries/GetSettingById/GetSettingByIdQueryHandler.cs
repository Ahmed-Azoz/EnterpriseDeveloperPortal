using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetSettingById;

/// <summary>Handles <see cref="GetSettingByIdQuery"/> using the untracked read-only repository lookup to avoid change-tracker overhead.</summary>
public class GetSettingByIdQueryHandler : IRequestHandler<GetSettingByIdQuery, SettingDto?>
{
    private readonly ISettingRepository _repo;

    public GetSettingByIdQueryHandler(ISettingRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// Uses the untracked read-only lookup to avoid change-tracker overhead;
    /// this handler never writes to the database.
    /// </summary>
    public async Task<SettingDto?> Handle(GetSettingByIdQuery request, CancellationToken cancellationToken)
    {
        var s = await _repo.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        if (s is null) return null;
        return new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Description = s.Description };
    }
}
