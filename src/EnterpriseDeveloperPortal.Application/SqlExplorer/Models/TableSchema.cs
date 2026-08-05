namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>
/// Full schema description for a single table:
/// table identity, ordered columns, primary-key column names, and foreign-key relationships.
/// </summary>
public sealed class TableSchema
{
    public TableInfo                   Table          { get; init; } = null!;
    public IReadOnlyList<ColumnInfo>   Columns        { get; init; } = Array.Empty<ColumnInfo>();
    public IReadOnlyList<string>       PrimaryKeys    { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ForeignKeyInfo> ForeignKeys  { get; init; } = Array.Empty<ForeignKeyInfo>();
}
