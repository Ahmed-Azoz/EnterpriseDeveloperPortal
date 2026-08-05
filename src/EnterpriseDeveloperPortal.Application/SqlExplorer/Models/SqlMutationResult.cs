namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

/// <summary>Result of an UPDATE or DELETE statement executed against an external database.</summary>
public sealed class SqlMutationResult
{
    public int    AffectedRows { get; init; }
    public string ExecutedSql  { get; init; } = string.Empty;
}
