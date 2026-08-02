namespace EnterpriseDeveloperPortal.Application.Explorer;

public enum ConditionOperator
{
    Equal,
    NotEqual,
    Contains,
    StartsWith,
    EndsWith,
    GreaterThan,
    LessThan,
    GreaterOrEqual,
    LessOrEqual,
    In
}

public class Condition
{
    public string Field { get; set; } = null!;
    public ConditionOperator Operator { get; set; }
    public object? Value { get; set; }
}

public enum GroupOperator
{
    And,
    Or
}

public class ConditionGroup
{
    public GroupOperator Operator { get; set; } = GroupOperator.And;
    public List<Condition> Conditions { get; set; } = new();
    public List<ConditionGroup> Groups { get; set; } = new();
}

public class SortDescriptor
{
    public string Field { get; set; } = null!;
    public bool Descending { get; set; }
}

public class Pagination
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Non-generic explorer query request.
/// The entity name is resolved internally by the service; persistence types are never exposed to callers.
/// </summary>
public class ExplorerQueryRequest
{
    /// <summary>Known entity name: Category, Project, ProjectIntegration, Setting, Permission, Role, Audit.</summary>
    public string EntityName { get; set; } = null!;
    public ConditionGroup? Filter { get; set; }
    public List<SortDescriptor>? Sorts { get; set; }
    public Pagination? Pagination { get; set; }
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
