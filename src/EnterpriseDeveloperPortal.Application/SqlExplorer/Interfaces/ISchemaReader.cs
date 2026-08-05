using System.Data.Common;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;

/// <summary>
/// Reads structural metadata (tables, columns, primary keys, foreign keys)
/// from a target SQL Server database via ADO.NET INFORMATION_SCHEMA queries.
/// <para>
/// The caller is responsible for opening the connection (via
/// <c>IDatabaseConnectionFactory</c>) before calling these methods.
/// </para>
/// </summary>
public interface ISchemaReader
{
    /// <summary>Returns all base tables in the target database, ordered by schema then name.</summary>
    Task<IReadOnlyList<TableInfo>> GetTablesAsync(
        DbConnection      connection,
        CancellationToken cancellationToken = default);

    /// <summary>Returns all views in the target database, ordered by schema then name.</summary>
    Task<IReadOnlyList<TableInfo>> GetViewsAsync(
        DbConnection      connection,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns full schema for a single table: columns in ordinal order,
    /// primary-key column names, and outbound foreign-key relationships.
    /// Returns <see langword="null"/> when the table has no columns (table not found).
    /// </summary>
    Task<TableSchema?> GetTableSchemaAsync(
        DbConnection      connection,
        string            schema,
        string            tableName,
        CancellationToken cancellationToken = default);
}
