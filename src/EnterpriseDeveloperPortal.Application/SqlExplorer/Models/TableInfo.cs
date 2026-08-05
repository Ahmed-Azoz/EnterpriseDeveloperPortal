namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>Represents a single table discovered by SchemaReader.</summary>
public sealed class TableInfo
{
    public string Schema { get; init; } = null!;
    public string Name   { get; init; } = null!;

    /// <summary>Bracket-quoted, safe identifier used directly in SQL: <c>[Schema].[Name]</c>.</summary>
    public string FullName => $"[{Schema}].[{Name}]";
}
