namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Minimal abstraction over <c>ApplicationDbContext</c> that the Application layer uses to save
/// changes without taking a direct dependency on the EF Core <c>DbContext</c> base class.
/// </summary>
public interface IApplicationDbContext
{
    /// <summary>
    /// Persists all pending changes tracked by the context.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
