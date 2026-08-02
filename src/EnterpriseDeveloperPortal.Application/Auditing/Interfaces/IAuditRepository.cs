using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Interfaces;

public interface IAuditRepository
{
    Task AddAsync(AuditRecord record, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single audit record by its primary key, or <c>null</c> if not found.
    /// Performed as a server-side point-lookup; does not load the full table.
    /// </summary>
    Task<AuditRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditRecord>> QueryAsync(DateTime? from = null, DateTime? to = null, Guid? userId = null, string? eventType = null, CancellationToken cancellationToken = default);
}
