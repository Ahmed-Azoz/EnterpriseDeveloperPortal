using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Auditing.Interfaces;

/// <summary>
/// Repository contract for <see cref="AuditRecord"/> persistence operations.
/// All writes come through <c>AuditService</c>; reads are used by query handlers.
/// </summary>
public interface IAuditRepository
{
    /// <summary>Stages a new audit record for insertion.</summary>
    /// <param name="record">The record to persist.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AddAsync(AuditRecord record, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single audit record by its primary key, or <see langword="null"/> if not found.
    /// Performed as a server-side point-lookup using <c>AsNoTracking</c>;
    /// does not load the full audit table.
    /// </summary>
    /// <param name="id">The primary key of the audit record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<AuditRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries audit records with optional date-range, user, and event-type filters.
    /// All filters are applied server-side.
    /// </summary>
    /// <param name="from">Inclusive lower bound for <see cref="AuditRecord.Timestamp"/>.</param>
    /// <param name="to">Inclusive upper bound for <see cref="AuditRecord.Timestamp"/>.</param>
    /// <param name="userId">Filter to records created by this user ID.</param>
    /// <param name="eventType">Filter to records of this event type string.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<AuditRecord>> QueryAsync(
        DateTime? from             = null,
        DateTime? to               = null,
        Guid?     userId           = null,
        string?   eventType        = null,
        CancellationToken cancellationToken = default);
}
