namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>Result of a SELECT query executed against an external database.</summary>
public sealed class SqlQueryResult
{
    public IReadOnlyList<string>                       Columns      { get; init; } = Array.Empty<string>();
    public IReadOnlyList<Dictionary<string, object?>>  Rows         { get; init; } = Array.Empty<Dictionary<string, object?>>();
    public int                                         TotalCount   { get; init; }
    public int                                         Page         { get; init; }
    public int                                         PageSize     { get; init; }

    /// <summary>The parameterized SQL statement that was executed (for transparency).</summary>
    public string ExecutedSql { get; init; } = string.Empty;
}
