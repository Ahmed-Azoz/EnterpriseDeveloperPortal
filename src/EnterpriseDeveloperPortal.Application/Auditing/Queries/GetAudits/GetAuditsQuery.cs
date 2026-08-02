using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;

/// <summary>
/// Query that returns a filtered list of audit records.
/// All filters are optional; omitting all parameters returns the complete audit history.
/// </summary>
/// <param name="From">Inclusive lower bound for the event timestamp. Pass <see langword="null"/> for no lower bound.</param>
/// <param name="To">Inclusive upper bound for the event timestamp. Pass <see langword="null"/> for no upper bound.</param>
/// <param name="UserId">Filter to records produced by this specific user.</param>
/// <param name="EventType">Filter to records of this event type string (e.g. <c>"Login"</c>).</param>
public record GetAuditsQuery(
    DateTime? From      = null,
    DateTime? To        = null,
    Guid?     UserId    = null,
    string?   EventType = null
) : IRequest<IReadOnlyList<AuditDto>>;
