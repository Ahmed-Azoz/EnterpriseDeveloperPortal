using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;

/// <summary>
/// Reads structural metadata (tables, columns, primary keys, foreign keys)
/// from a target SQL Server database via ADO.NET INFORMATION_SCHEMA queries.
/// The connection string must include a plaintext password — the caller is
/// responsible for decrypting it from <c>ProjectDatabaseConnection.EncryptedPassword</c>.
/// </summary>
public interface ISchemaReader
{
    /// <summary>Returns all base tables in the target database, ordered by schema then name.</summary>
    Task<IReadOnlyList<TableInfo>> GetTablesAsync(
        string connectionString,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns full schema for a single table: columns in ordinal order,
    /// primary-key column names, and outbound foreign-key relationships.
    /// </summary>
    Task<TableSchema?> GetTableSchemaAsync(
        string connectionString,
        string schema,
        string tableName,
        CancellationToken cancellationToken = default);
}
