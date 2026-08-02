using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;

/// <summary>
/// Query that returns a single audit record by its primary key,
/// or <see langword="null"/> if no matching record exists.
/// </summary>
/// <param name="Id">The primary key of the audit record to retrieve.</param>
public record GetAuditByIdQuery(Guid Id) : IRequest<AuditDto?>;
