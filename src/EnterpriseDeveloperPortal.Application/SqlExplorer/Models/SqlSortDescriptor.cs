namespace EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

public sealed class SqlSortDescriptor
{
    public string Column     { get; init; } = null!;
    public bool   Descending { get; init; }
}
