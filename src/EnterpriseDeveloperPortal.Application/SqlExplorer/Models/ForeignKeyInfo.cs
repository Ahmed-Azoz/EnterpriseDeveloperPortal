namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>Describes a single foreign-key relationship from a column to another table.</summary>
public sealed class ForeignKeyInfo
{
    public string ConstraintName    { get; init; } = null!;
    public string ColumnName        { get; init; } = null!;
    public string ReferencedSchema  { get; init; } = null!;
    public string ReferencedTable   { get; init; } = null!;
    public string ReferencedColumn  { get; init; } = null!;
}
