using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;

/// <summary>
/// Builds and executes parameterized SQL statements against an external database.
/// <para>
/// All column and table names are validated against <paramref name="schema"/> before any
/// SQL is generated — user-supplied identifiers are never interpolated directly.
/// Values are always bound as <c>SqlParameter</c> objects.
/// </para>
/// </summary>
public interface ISqlExecutionService
{
    /// <summary>Executes a paginated SELECT query and returns the rows as dictionaries.</summary>
    Task<Result<SqlQueryResult>> ExecuteSelectAsync(
        string            connectionString,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an UPDATE statement.
    /// Returns <see cref="Result.Failure"/> when no WHERE conditions are supplied
    /// (unconditional updates are blocked).
    /// </summary>
    Task<Result<SqlMutationResult>> ExecuteUpdateAsync(
        string            connectionString,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a DELETE statement.
    /// Returns <see cref="Result.Failure"/> when no WHERE conditions are supplied
    /// (unconditional deletes are blocked).
    /// </summary>
    Task<Result<SqlMutationResult>> ExecuteDeleteAsync(
        string            connectionString,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);
}
