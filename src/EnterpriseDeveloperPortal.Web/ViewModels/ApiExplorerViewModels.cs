using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

public class ApiExplorerIndexModel
{
    public IEnumerable<EnterpriseDeveloperPortal.Domain.Entities.Project> Projects { get; set; } =
        Enumerable.Empty<EnterpriseDeveloperPortal.Domain.Entities.Project>();
}

public class ApiExecuteRequest
{
    public string SwaggerUrl { get; set; } = null!;
    public string Path { get; set; } = null!;
    public string OperationId { get; set; } = null!;
    public Dictionary<string, string?> QueryParameters { get; set; } = new();
}
