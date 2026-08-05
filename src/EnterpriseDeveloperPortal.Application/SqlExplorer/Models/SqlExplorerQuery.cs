namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>
/// Fully-described visual query built by the UI.
/// Column names are validated against <see cref="TableSchema"/> before SQL is generated.
/// </summary>
public sealed class SqlExplorerQuery
{
    public Guid   EnvironmentId    { get; init; }
    public string TableSchema      { get; init; } = null!;
    public string TableName        { get; init; } = null!;

    /// <summary>Columns to project in SELECT. Empty = all columns (SELECT *).</summary>
    public IReadOnlyList<string>           SelectedColumns { get; init; } = Array.Empty<string>();

    /// <summary>WHERE conditions contributed by the query builder.</summary>
    public IReadOnlyList<SqlCondition>     Conditions      { get; init; } = Array.Empty<SqlCondition>();

    /// <summary>AND or OR — logical operator joining top-level conditions.</summary>
    public string                          ConditionLogic  { get; init; } = "AND";

    public IReadOnlyList<SqlSortDescriptor> Sorts          { get; init; } = Array.Empty<SqlSortDescriptor>();

    public int Page     { get; init; } = 1;
    public int PageSize { get; init; } = 100;

    /// <summary>Column → value pairs for UPDATE statements. Empty for SELECT and DELETE.</summary>
    public IReadOnlyDictionary<string, string?> UpdateValues { get; init; } =
        new Dictionary<string, string?>();
}
