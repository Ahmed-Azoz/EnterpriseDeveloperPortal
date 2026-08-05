using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;

/// <summary>Represents the SQL operation being authorized.</summary>
public enum SqlOperation { Select, Update, Delete }

/// <summary>
/// Authorizes SQL Explorer operations against a project environment.
/// Checks feature flags (<c>SqlExplorerEnabled</c>, <c>UpdateEnabled</c>, <c>DeleteEnabled</c>)
/// and ensures the current user is authenticated.
/// </summary>
public interface ISqlAuthorizationService
{
    /// <summary>
    /// Returns <see cref="Result.Success"/> if the current user may execute
    /// <paramref name="operation"/> against <paramref name="environmentId"/>.
    /// Returns <see cref="Result.Failure"/> with a human-readable reason otherwise.
    /// </summary>
    Task<Result> AuthorizeAsync(
        Guid             environmentId,
        SqlOperation     operation,
        CancellationToken cancellationToken = default);
}
