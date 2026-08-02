using MediatR;
using EnterpriseDeveloperPortal.Application.Auditing.Dtos;

namespace EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;

public record GetAuditByIdQuery(Guid Id) : IRequest<AuditDto?>;
