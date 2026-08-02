namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Encapsulates a single unit of work that flushes pending EF Core changes to the database.
/// Inject this interface (rather than <see cref="IApplicationDbContext"/> directly) in command
/// handlers that need to commit but should not access the <c>DbSet</c> properties.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending changes tracked by the underlying <c>DbContext</c>.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
