using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;

/// <summary>Handles <see cref="GetAuditByIdQuery"/> using a server-side point-lookup rather than loading the full audit table.</summary>
public class GetAuditByIdQueryHandler : IRequestHandler<GetAuditByIdQuery, AuditDto?>
{
    private readonly IAuditRepository _repository;

    public GetAuditByIdQueryHandler(IAuditRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Loads a single audit record by its primary key using a server-side point-lookup.
    /// This replaces the previous pattern of loading the full table and filtering in memory.
    /// </summary>
    public async Task<AuditDto?> Handle(GetAuditByIdQuery request, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(request.Id, cancellationToken);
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
        ReplayData          = a.ReplayData,
    };
}
