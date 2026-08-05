namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>Metadata for a single column in a table.</summary>
public sealed class ColumnInfo
{
    public string  Name            { get; init; } = null!;
    public string  DataType        { get; init; } = null!;
    public bool    IsNullable      { get; init; }
    public int?    MaxLength       { get; init; }
    public int     OrdinalPosition { get; init; }
    public bool    IsPrimaryKey    { get; init; }
    public bool    IsForeignKey    { get; init; }

    /// <summary>True when the column type supports text-style operators (LIKE, STARTS WITH, ENDS WITH).</summary>
    public bool IsTextual => DataType is "char" or "nchar" or "varchar" or "nvarchar"
                                      or "text" or "ntext" or "xml";

    /// <summary>True when the column type supports numeric comparison operators (&gt;, &lt;, …).</summary>
    public bool IsNumeric => DataType is "int" or "bigint" or "smallint" or "tinyint"
                                      or "decimal" or "numeric" or "float" or "real"
                                      or "money" or "smallmoney";
}
