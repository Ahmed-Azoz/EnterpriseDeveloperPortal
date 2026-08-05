namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>
/// A single WHERE-clause condition contributed by the visual query builder.
/// The <see cref="Value"/> is only null for null-check operators.
/// </summary>
public sealed class SqlCondition
{
    /// <summary>Column name (validated against schema before use).</summary>
    public string  Column   { get; init; } = null!;

    /// <summary>
    /// Operator string: =, !=, &gt;, &lt;, &gt;=, &lt;=, LIKE, NOT LIKE,
    /// STARTS WITH, ENDS WITH, IS NULL, IS NOT NULL.
    /// </summary>
    public string  Operator { get; init; } = "=";

    /// <summary>User-supplied value; bound as a SqlParameter — never interpolated.</summary>
    public string? Value    { get; init; }
}
