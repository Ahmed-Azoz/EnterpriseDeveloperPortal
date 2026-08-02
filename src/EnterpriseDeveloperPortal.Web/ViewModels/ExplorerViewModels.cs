using EnterpriseDeveloperPortal.Application.Explorer;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

public class ExplorerRequest
{
    public Guid ProjectId { get; set; }
    public string TableName { get; set; } = null!;
    public string Action { get; set; } = "Select";
    public ConditionGroup? ConditionGroup { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class ExplorerIndexViewModel
{
    public IEnumerable<EnterpriseDeveloperPortal.Domain.Entities.Project> Projects { get; set; } =
        Enumerable.Empty<EnterpriseDeveloperPortal.Domain.Entities.Project>();
}
