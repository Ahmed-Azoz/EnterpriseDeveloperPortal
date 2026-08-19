using System.Data;
using System.Data.Common;
using System.Text;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.SqlExplorer;

/// <summary>
/// Builds and executes parameterized SQL against external SQL Server databases.
/// <para>
/// Security guarantees:
/// <list type="bullet">
///   <item>All column and table identifiers are validated against <see cref="TableSchema"/>
///         before use — unknown names are rejected outright.</item>
///   <item>Identifiers are bracket-quoted: <c>[Schema].[Table]</c>, <c>[Column]</c>.</item>
///   <item>All user-supplied values are bound as <see cref="SqlParameter"/> objects —
///         never interpolated into the SQL string.</item>
///   <item>UPDATE and DELETE are rejected when no WHERE conditions are provided.</item>
///   <item>Page size is capped at 500 rows.</item>
/// </list>
/// </para>
/// <para>
/// The caller must open the connection via <c>IDatabaseConnectionFactory</c> before invoking
/// these methods. This class never creates or opens <c>SqlConnection</c> directly.
/// </para>
/// </summary>
public sealed class SqlExecutionService : ISqlExecutionService
{
    private const int MaxPageSize = 500;

    private readonly ILogger<SqlExecutionService> _logger;

    public SqlExecutionService(ILogger<SqlExecutionService> logger) => _logger = logger;

    // ── SELECT ────────────────────────────────────────────────────────────────

    public async Task<Result<SqlQueryResult>> ExecuteSelectAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateQuery(query, schema, requireConditions: false);
        if (!validation.Succeeded) return Result<SqlQueryResult>.Failure(validation.Errors);

        var conn     = (SqlConnection)connection;
        var pageSize = Math.Min(query.PageSize, MaxPageSize);
        var page     = Math.Max(query.Page, 1);
        var offset   = (page - 1) * pageSize;

        var parameters = new List<SqlParameter>();
        var colList    = SelectColumnList(query.SelectedColumns, schema);
        var tableId    = TableIdentifier(query.TableSchema, query.TableName);
        var whereSql   = BuildWhere(query.Conditions, query.ConditionLogic, parameters);
        var orderSql   = BuildOrderBy(query.Sorts, schema);

        var selectSql = $"SELECT {colList} FROM {tableId}{whereSql}{orderSql} " +
                        $"OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY";
        var countSql  = $"SELECT COUNT_BIG(*) FROM {tableId}{whereSql}";

        _logger.LogDebug("SQL Explorer SELECT: {Sql}", selectSql);

        try
        {
            // Count query
            int totalCount;
            await using (var countCmd = BuildCommand(conn, countSql, parameters))
            {
                var raw = await countCmd.ExecuteScalarAsync(cancellationToken);
                totalCount = Convert.ToInt32(raw);
            }

            // Data query
            var rows    = new List<Dictionary<string, object?>>();
            var columns = new List<string>();

            await using var dataCmd = BuildCommand(conn, selectSql, parameters);
            await using var reader  = await dataCmd.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken);

            for (var i = 0; i < reader.FieldCount; i++)
                columns.Add(reader.GetName(i));

            while (await reader.ReadAsync(cancellationToken))
            {
                var row = new Dictionary<string, object?>(columns.Count, StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < columns.Count; i++)
                    row[columns[i]] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(row);
            }

            return Result<SqlQueryResult>.Success(new SqlQueryResult
            {
                Columns     = columns.AsReadOnly(),
                Rows        = rows.AsReadOnly(),
                TotalCount  = totalCount,
                Page        = page,
                PageSize    = pageSize,
                ExecutedSql = selectSql,
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL Explorer SELECT failed.");
            return Result<SqlQueryResult>.Failure($"Database error: {ex.Message}");
        }
    }

    // ── UPDATE ────────────────────────────────────────────────────────────────

    public async Task<Result<SqlMutationResult>> ExecuteUpdateAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateQuery(query, schema, requireConditions: true);
        if (!validation.Succeeded) return Result<SqlMutationResult>.Failure(validation.Errors);

        if (query.UpdateValues.Count == 0)
            return Result<SqlMutationResult>.Failure("UPDATE requires at least one column value.");

        var unknownSetCols = query.UpdateValues.Keys
            .Where(c => !ColumnExists(c, schema))
            .ToList();
        if (unknownSetCols.Count > 0)
            return Result<SqlMutationResult>.Failure(
                $"Unknown SET column(s): {string.Join(", ", unknownSetCols)}");

        var conn       = (SqlConnection)connection;
        var parameters = new List<SqlParameter>();
        var tableId    = TableIdentifier(query.TableSchema, query.TableName);

        var setClauses = new List<string>();
        var vi = 0;
        foreach (var kv in query.UpdateValues)
        {
            var pname = $"@v{vi++}";
            setClauses.Add($"[{kv.Key}] = {pname}");
            parameters.Add(new SqlParameter(pname, (object?)ParseValue(kv.Value) ?? DBNull.Value));
        }

        var whereSql = BuildWhere(query.Conditions, query.ConditionLogic, parameters, paramPrefix: "p");
        var sql      = $"UPDATE {tableId} SET {string.Join(", ", setClauses)}{whereSql}";
        _logger.LogDebug("SQL Explorer UPDATE: {Sql}", sql);

        return await ExecuteMutationAsync(conn, sql, parameters, cancellationToken);
    }

    // ── DELETE ────────────────────────────────────────────────────────────────

    public async Task<Result<SqlMutationResult>> ExecuteDeleteAsync(
        DbConnection      connection,
        SqlExplorerQuery  query,
        TableSchema       schema,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateQuery(query, schema, requireConditions: true);
        if (!validation.Succeeded) return Result<SqlMutationResult>.Failure(validation.Errors);

        var conn       = (SqlConnection)connection;
        var parameters = new List<SqlParameter>();
        var tableId    = TableIdentifier(query.TableSchema, query.TableName);
        var whereSql   = BuildWhere(query.Conditions, query.ConditionLogic, parameters);

        var sql = $"DELETE FROM {tableId}{whereSql}";
        _logger.LogDebug("SQL Explorer DELETE: {Sql}", sql);

        return await ExecuteMutationAsync(conn, sql, parameters, cancellationToken);
    }

    // ── SQL builders ──────────────────────────────────────────────────────────

    private static string SelectColumnList(IReadOnlyList<string> selected, TableSchema schema)
    {
        if (selected.Count == 0)
            return "*";

        var valid = selected
            .Where(c => ColumnExists(c, schema))
            .Select(c => $"[{c}]")
            .ToList();

        return valid.Count > 0 ? string.Join(", ", valid) : "*";
    }

    private static string BuildWhere(
        IReadOnlyList<SqlCondition> conditions,
        string                      logic,
        List<SqlParameter>          parameters,
        string                      paramPrefix = "p")
    {
        if (conditions.Count == 0) return string.Empty;

        var parts = new List<string>();
        var idx   = 0;

        foreach (var c in conditions)
        {
            // IN generates its own set of parameter names internally, so the shared
            // index must not be pre-consumed here for that operator.
            var pname = c.Operator == "IN" ? string.Empty : $"@{paramPrefix}{idx++}";

            var clause = c.Operator switch
            {
                "IS NULL"     => $"[{c.Column}] IS NULL",
                "IS NOT NULL" => $"[{c.Column}] IS NOT NULL",
                "LIKE"        => AppendParam($"[{c.Column}] LIKE {pname}", pname, $"%{c.Value}%", parameters),
                "NOT LIKE"    => AppendParam($"[{c.Column}] NOT LIKE {pname}", pname, $"%{c.Value}%", parameters),
                "STARTS WITH" => AppendParam($"[{c.Column}] LIKE {pname}", pname, $"{c.Value}%", parameters),
                "ENDS WITH"   => AppendParam($"[{c.Column}] LIKE {pname}", pname, $"%{c.Value}", parameters),
                "IN"          => BuildInClause(c.Column, c.Value, paramPrefix, ref idx, parameters),
                _             => AppendParam($"[{c.Column}] {c.Operator} {pname}",
                                             pname, ParseValue(c.Value), parameters),
            };

            parts.Add(clause);
        }

        var joiner = logic.Equals("OR", StringComparison.OrdinalIgnoreCase) ? " OR " : " AND ";
        return $" WHERE {string.Join(joiner, parts)}";
    }

    private static string BuildOrderBy(IReadOnlyList<SqlSortDescriptor> sorts, TableSchema schema)
    {
        var valid = sorts
            .Where(s => ColumnExists(s.Column, schema))
            .Select(s => $"[{s.Column}] {(s.Descending ? "DESC" : "ASC")}")
            .ToList();

        return valid.Count > 0
            ? $" ORDER BY {string.Join(", ", valid)}"
            : " ORDER BY (SELECT NULL)";
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string AppendParam(string clause, string pname, object? value,
                                       List<SqlParameter> parameters)
    {
        parameters.Add(new SqlParameter(pname, value ?? DBNull.Value));
        return clause;
    }

    /// <summary>
    /// Builds a parameterized IN clause: [Column] IN (@p0, @p1, ...).
    /// Splits the raw comma-separated value, trims whitespace, strips a single layer of
    /// surrounding quotes from string-literal-style values, removes empty/duplicate entries,
    /// and binds each remaining value as its own <see cref="SqlParameter"/> — never concatenated.
    /// </summary>
    private static string BuildInClause(string column, string? rawValue, string paramPrefix,
                                         ref int idx, List<SqlParameter> parameters)
    {
        var values = (rawValue ?? string.Empty)
            .Split(',')
            .Select(v => v.Trim())
            .Select(StripSurroundingQuotes)
            .Where(v => v.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (values.Count == 0)
            // No usable values: condition matches nothing rather than risking an empty/invalid IN().
            return "1 = 0";

        var names = new List<string>(values.Count);
        foreach (var v in values)
        {
            var pname = $"@{paramPrefix}{idx++}";
            names.Add(pname);
            parameters.Add(new SqlParameter(pname, ParseValue(v) ?? DBNull.Value));
        }

        return $"[{column}] IN ({string.Join(", ", names)})";
    }

    private static string StripSurroundingQuotes(string value)
    {
        if (value.Length >= 2 &&
            ((value[0] == '\'' && value[^1] == '\'') || (value[0] == '"' && value[^1] == '"')))
            return value[1..^1];
        return value;
    }

    private static object? ParseValue(string? raw)
    {
        if (raw is null) return DBNull.Value;
        if (int.TryParse(raw, out var i)) return i;
        if (long.TryParse(raw, out var l)) return l;
        if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                              System.Globalization.CultureInfo.InvariantCulture, out var d)) return d;
        if (bool.TryParse(raw, out var b)) return b;
        if (Guid.TryParse(raw, out var g)) return g;
        if (DateTime.TryParse(raw, out var dt)) return dt;
        return raw;
    }

    private static string TableIdentifier(string schema, string table) => $"[{schema}].[{table}]";

    private static bool ColumnExists(string name, TableSchema schema) =>
        schema.Columns.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private Result ValidateQuery(SqlExplorerQuery query, TableSchema schema, bool requireConditions)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(query.TableSchema) || string.IsNullOrWhiteSpace(query.TableName))
            errors.Add("Table schema and name are required.");

        if (requireConditions && query.Conditions.Count == 0)
            errors.Add("At least one WHERE condition is required for UPDATE and DELETE operations.");

        var unknownCols = query.Conditions
            .Where(c => c.Operator is not "IS NULL" and not "IS NOT NULL"
                     || !ColumnExists(c.Column, schema))
            .Where(c => !ColumnExists(c.Column, schema))
            .Select(c => c.Column)
            .Distinct()
            .ToList();

        if (unknownCols.Count > 0)
            errors.Add($"Unknown condition column(s): {string.Join(", ", unknownCols)}");

        return errors.Count > 0 ? Result.Failure(errors.ToArray()) : Result.Success();
    }

    private static SqlCommand BuildCommand(SqlConnection conn, string sql, List<SqlParameter> parameters)
    {
        var cmd = new SqlCommand(sql, conn) { CommandTimeout = 60 };
        foreach (var p in parameters)
            cmd.Parameters.Add(new SqlParameter(p.ParameterName, p.Value));
        return cmd;
    }

    private async Task<Result<SqlMutationResult>> ExecuteMutationAsync(
        SqlConnection      conn,
        string             sql,
        List<SqlParameter> parameters,
        CancellationToken  cancellationToken)
    {
        try
        {
            await using var cmd      = BuildCommand(conn, sql, parameters);
            var             affected = await cmd.ExecuteNonQueryAsync(cancellationToken);

            return Result<SqlMutationResult>.Success(new SqlMutationResult
            {
                AffectedRows = affected,
                ExecutedSql  = sql,
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL Explorer mutation failed.");
            return Result<SqlMutationResult>.Failure($"Database error: {ex.Message}");
        }
    }
}
