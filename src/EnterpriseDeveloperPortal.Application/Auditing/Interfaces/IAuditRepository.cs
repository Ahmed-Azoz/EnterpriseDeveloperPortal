using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Interfaces;

public interface IAuditRepository
{
    Task AddAsync(AuditRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditRecord>> QueryAsync(DateTime? from = null, DateTime? to = null, Guid? userId = null, string? eventType = null, CancellationToken cancellationToken = default);
}
