using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;

public class GetAuditByIdQueryHandler : IRequestHandler<GetAuditByIdQuery, AuditDto?>
{
    private readonly IAuditRepository _repository;

    public GetAuditByIdQueryHandler(IAuditRepository repository)
    {
        _repository = repository;
    }

    public async Task<AuditDto?> Handle(GetAuditByIdQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.QueryAsync(cancellationToken: cancellationToken);
        var item = list.FirstOrDefault(a => a.Id == request.Id);
        return item is null ? null : MapToDto(item);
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
