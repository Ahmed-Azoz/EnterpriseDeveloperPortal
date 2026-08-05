using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

// ── Internal portal entity explorer (Sprint 1) ────────────────────────────────

public class ExplorerRequest
{
    public Guid         ProjectId      { get; set; }
    public string       TableName      { get; set; } = null!;
    public string       Action         { get; set; } = "Select";
    public ConditionGroup? ConditionGroup { get; set; }
    public int          Page           { get; set; } = 1;
    public int          PageSize       { get; set; } = 50;
}

public class ExplorerIndexViewModel
{
    public IEnumerable<EnterpriseDeveloperPortal.Domain.Entities.Project> Projects { get; set; } =
        Enumerable.Empty<EnterpriseDeveloperPortal.Domain.Entities.Project>();
}

// ── SQL Explorer (Sprint 2) ────────────────────────────────────────────────────

/// <summary>Request body for all SQL Explorer execute endpoints.</summary>
public class SqlExplorerRequest
{
    public Guid                   EnvironmentId  { get; set; }
    public string                 TableSchema    { get; set; } = null!;
    public string                 TableName      { get; set; } = null!;

    /// <summary>Columns to project (empty = SELECT *).</summary>
    public List<string>           SelectedColumns { get; set; } = new();

    public List<SqlConditionDto>  Conditions      { get; set; } = new();

    /// <summary>"AND" or "OR".</summary>
    public string                 ConditionLogic  { get; set; } = "AND";

    public List<SqlSortDto>       Sorts           { get; set; } = new();

    public int  Page     { get; set; } = 1;
    public int  PageSize { get; set; } = 100;

    /// <summary>Column → value pairs for UPDATE.</summary>
    public Dictionary<string, string?> UpdateValues { get; set; } = new();
}

public class SqlConditionDto
{
    public string  Column   { get; set; } = null!;
    public string  Operator { get; set; } = "=";
    public string? Value    { get; set; }
}

public class SqlSortDto
{
    public string Column     { get; set; } = null!;
    public bool   Descending { get; set; }
}

/// <summary>Lightweight environment descriptor returned by GetSqlEnvironments.</summary>
public class SqlEnvironmentDto
{
    public Guid   Id            { get; set; }
    public string Name          { get; set; } = null!;
    public string Type          { get; set; } = null!;   // "Production" / "Pre-Production"
    public bool   UpdateEnabled { get; set; }
    public bool   DeleteEnabled { get; set; }
}
