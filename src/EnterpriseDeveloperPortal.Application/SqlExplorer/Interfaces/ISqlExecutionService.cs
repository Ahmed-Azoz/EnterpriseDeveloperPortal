using System.Data.Common;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;

/// <summary>
/// Builds and executes parameterized SQL statements against an external database.
/// <para>
/// Security guarantees:
/// <list type="bullet">
///   <item>All column and table names are validated against <paramref name="schema"/> before any
///         SQL is generated — user-supplied identifiers are never interpolated directly.</item>
///   <item>Identifiers are bracket-quoted: <c>[Schema].[Table]</c>, <c>[Column]</c>.</item>
///   <item>All user-supplied values are bound as SQL parameters — never interpolated.</item>
///   <item>UPDATE and DELETE are rejected when no WHERE conditions are supplied.</item>
///   <item>Page size is capped at 500 rows.</item>
/// </list>
/// </para>
/// <para>
/// The caller is responsible for opening the connection (via
/// <c>IDatabaseConnectionFactory</c>) before calling these methods.
/// </para>
/// </summary>
public interface ISqlExecutionService
{
    /// <summary>Executes a paginated SELECT query and returns the rows as dictionaries.</summary>
    Task<Result<SqlQueryResult>> ExecuteSelectAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an UPDATE statement.
    /// Returns <see cref="Result.Failure"/> when no WHERE conditions are supplied.
    /// </summary>
    Task<Result<SqlMutationResult>> ExecuteUpdateAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a DELETE statement.
    /// Returns <see cref="Result.Failure"/> when no WHERE conditions are supplied.
    /// </summary>
    Task<Result<SqlMutationResult>> ExecuteDeleteAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default);
}
