using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;

/// <summary>Handles <see cref="GetAuditsQuery"/> by delegating to <see cref="IAuditRepository.QueryAsync"/> with the requested filters.</summary>
public class GetAuditsQueryHandler : IRequestHandler<GetAuditsQuery, IReadOnlyList<AuditDto>>
{
    private readonly IAuditRepository _repository;

    public GetAuditsQueryHandler(IAuditRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<AuditDto>> Handle(GetAuditsQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.QueryAsync(request.From, request.To, request.UserId, request.EventType, cancellationToken);
        return list.Select(MapToDto).ToList().AsReadOnly();
    }

    private static AuditDto MapToDto(AuditRecord a) => new()
    {
        Id                  = a.Id,
        EventType           = a.EventType.ToString(),
        Timestamp           = a.Timestamp,
        UserId              = a.UserId,
        UserName            = a.UserName,
        ResourceType        = a.ResourceType,
        ResourceIdentifier  = a.ResourceIdentifier,
        Action              = a.Action,
        OldValuesJson       = a.OldValuesJson,
        NewValuesJson       = a.NewValuesJson,
        DeletedSnapshotJson = a.DeletedSnapshotJson,
        ExecutionTimeMs     = a.ExecutionTimeMs,
        Browser             = a.Browser,
        IpAddress           = a.IpAddress,
        CorrelationId       = a.CorrelationId,
        Endpoint            = a.Endpoint,
        ReplayData          = a.ReplayData
    };
}
