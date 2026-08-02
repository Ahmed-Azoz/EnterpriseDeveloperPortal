using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetSettingById;

public class GetSettingByIdQueryHandler : IRequestHandler<GetSettingByIdQuery, SettingDto?>
{
    private readonly ISettingRepository _repo;

    public GetSettingByIdQueryHandler(ISettingRepository repo)
    {
        _repo = repo;
    }

    public async Task<SettingDto?> Handle(GetSettingByIdQuery request, CancellationToken cancellationToken)
    {
        var s = await _repo.GetByIdAsync(request.Id, cancellationToken);
        if (s is null) return null;
        return new SettingDto { Id = s.Id, Key = s.Key, Value = s.Value, Description = s.Description };
    }
}
