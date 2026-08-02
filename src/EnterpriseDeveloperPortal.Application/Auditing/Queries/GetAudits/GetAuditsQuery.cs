using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;

public record GetAuditsQuery(
    DateTime? From      = null,
    DateTime? To        = null,
    Guid?     UserId    = null,
    string?   EventType = null
) : IRequest<IReadOnlyList<AuditDto>>;
