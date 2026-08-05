using System.Data;
using System.Data.Common;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.SqlExplorer;

/// <summary>
/// Reads structural metadata from a SQL Server database using ADO.NET INFORMATION_SCHEMA queries.
/// All queries are read-only; no schema changes are ever issued.
/// <para>
/// The caller must open the connection via <c>IDatabaseConnectionFactory</c> before invoking
/// these methods. This class never creates or opens <c>SqlConnection</c> directly.
/// </para>
/// </summary>
public sealed class SchemaReader : ISchemaReader
{
    private readonly ILogger<SchemaReader> _logger;

    public SchemaReader(ILogger<SchemaReader> logger) => _logger = logger;

    // ── ISchemaReader ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<TableInfo>> GetTablesAsync(
        DbConnection      connection,
        CancellationToken cancellationToken = default)
    {
        var conn = (SqlConnection)connection;

        const string sql = """
            SELECT TABLE_SCHEMA, TABLE_NAME
            FROM   INFORMATION_SCHEMA.TABLES
            WHERE  TABLE_TYPE = 'BASE TABLE'
            ORDER  BY TABLE_SCHEMA, TABLE_NAME
            """;

        var results = new List<TableInfo>();

        await using var cmd    = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new TableInfo
            {
                Schema = reader.GetString(0),
                Name   = reader.GetString(1),
            });
        }

        _logger.LogDebug("SchemaReader: found {Count} tables.", results.Count);
        return results.AsReadOnly();
    }

    public async Task<TableSchema?> GetTableSchemaAsync(
        DbConnection      connection,
        string            schema,
        string            tableName,
        CancellationToken cancellationToken = default)
    {
        var conn = (SqlConnection)connection;

        var columns     = await ReadColumnsAsync(conn, schema, tableName, cancellationToken);
        var primaryKeys = await ReadPrimaryKeysAsync(conn, schema, tableName, cancellationToken);
        var foreignKeys = await ReadForeignKeysAsync(conn, schema, tableName, cancellationToken);

        // Mark PK / FK flags on columns
        var pkSet = primaryKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fkSet = foreignKeys.Select(fk => fk.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var enriched = columns
            .Select(c => new ColumnInfo
            {
                Name            = c.Name,
                DataType        = c.DataType,
                IsNullable      = c.IsNullable,
                MaxLength       = c.MaxLength,
                OrdinalPosition = c.OrdinalPosition,
                IsPrimaryKey    = pkSet.Contains(c.Name),
                IsForeignKey    = fkSet.Contains(c.Name),
            })
            .ToList();

        if (enriched.Count == 0)
        {
            _logger.LogWarning("SchemaReader: table [{Schema}].[{Table}] returned no columns.", schema, tableName);
            return null;
        }

        return new TableSchema
        {
            Table       = new TableInfo { Schema = schema, Name = tableName },
            Columns     = enriched.AsReadOnly(),
            PrimaryKeys = primaryKeys,
            ForeignKeys = foreignKeys,
        };
    }

    public async Task<IReadOnlyList<TableInfo>> GetViewsAsync(
        DbConnection      connection,
        CancellationToken cancellationToken = default)
    {
        var conn = (SqlConnection)connection;

        const string sql = """
            SELECT TABLE_SCHEMA, TABLE_NAME
            FROM   INFORMATION_SCHEMA.VIEWS
            ORDER  BY TABLE_SCHEMA, TABLE_NAME
            """;

        var results = new List<TableInfo>();

        await using var cmd    = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new TableInfo
            {
                Schema = reader.GetString(0),
                Name   = reader.GetString(1),
            });
        }

        _logger.LogDebug("SchemaReader: found {Count} views.", results.Count);
        return results.AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static async Task<List<ColumnInfo>> ReadColumnsAsync(
        SqlConnection conn, string schema, string tableName, CancellationToken ct)
    {
        const string sql = """
            SELECT c.COLUMN_NAME,
                   c.DATA_TYPE,
                   c.IS_NULLABLE,
                   c.CHARACTER_MAXIMUM_LENGTH,
                   c.ORDINAL_POSITION
            FROM   INFORMATION_SCHEMA.COLUMNS c
            WHERE  c.TABLE_SCHEMA = @schema
              AND  c.TABLE_NAME   = @table
            ORDER  BY c.ORDINAL_POSITION
            """;

        var list = new List<ColumnInfo>();
        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table",  tableName);

        await using var r = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new ColumnInfo
            {
                Name            = r.GetString(0),
                DataType        = r.GetString(1),
                IsNullable      = r.GetString(2) == "YES",
                MaxLength       = r.IsDBNull(3) ? null : (int?)r.GetInt32(3),
                OrdinalPosition = r.GetInt32(4),
            });
        }

        return list;
    }

    private static async Task<IReadOnlyList<string>> ReadPrimaryKeysAsync(
        SqlConnection conn, string schema, string tableName, CancellationToken ct)
    {
        const string sql = """
            SELECT ku.COLUMN_NAME
            FROM   INFORMATION_SCHEMA.TABLE_CONSTRAINTS  tc
            JOIN   INFORMATION_SCHEMA.KEY_COLUMN_USAGE   ku
                   ON  tc.CONSTRAINT_NAME   = ku.CONSTRAINT_NAME
                   AND tc.CONSTRAINT_SCHEMA = ku.CONSTRAINT_SCHEMA
                   AND tc.TABLE_NAME        = ku.TABLE_NAME
            WHERE  tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
              AND  tc.TABLE_SCHEMA    = @schema
              AND  tc.TABLE_NAME      = @table
            ORDER  BY ku.ORDINAL_POSITION
            """;

        var list = new List<string>();
        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table",  tableName);

        await using var r = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, ct);
        while (await r.ReadAsync(ct))
            list.Add(r.GetString(0));

        return list.AsReadOnly();
    }

    private static async Task<IReadOnlyList<ForeignKeyInfo>> ReadForeignKeysAsync(
        SqlConnection conn, string schema, string tableName, CancellationToken ct)
    {
        const string sql = """
            SELECT rc.CONSTRAINT_NAME,
                   kcu.COLUMN_NAME,
                   kcu2.TABLE_SCHEMA  AS REF_SCHEMA,
                   kcu2.TABLE_NAME    AS REF_TABLE,
                   kcu2.COLUMN_NAME   AS REF_COLUMN
            FROM   INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS rc
            JOIN   INFORMATION_SCHEMA.KEY_COLUMN_USAGE        kcu
                   ON  rc.CONSTRAINT_NAME        = kcu.CONSTRAINT_NAME
                   AND rc.CONSTRAINT_SCHEMA      = kcu.TABLE_SCHEMA
            JOIN   INFORMATION_SCHEMA.KEY_COLUMN_USAGE        kcu2
                   ON  rc.UNIQUE_CONSTRAINT_NAME   = kcu2.CONSTRAINT_NAME
                   AND rc.UNIQUE_CONSTRAINT_SCHEMA = kcu2.TABLE_SCHEMA
                   AND kcu.ORDINAL_POSITION        = kcu2.ORDINAL_POSITION
            WHERE  kcu.TABLE_SCHEMA = @schema
              AND  kcu.TABLE_NAME   = @table
            ORDER  BY kcu.ORDINAL_POSITION
            """;

        var list = new List<ForeignKeyInfo>();
        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table",  tableName);

        await using var r = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new ForeignKeyInfo
            {
                ConstraintName   = r.GetString(0),
                ColumnName       = r.GetString(1),
                ReferencedSchema = r.GetString(2),
                ReferencedTable  = r.GetString(3),
                ReferencedColumn = r.GetString(4),
            });
        }

        return list.AsReadOnly();
    }
}
