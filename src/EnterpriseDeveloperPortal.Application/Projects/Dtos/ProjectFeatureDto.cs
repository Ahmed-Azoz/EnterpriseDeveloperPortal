namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

public class ProjectFeatureDto
{
    public Guid EnvironmentId      { get; set; }
    public bool SqlExplorerEnabled { get; set; }
    public bool ApiExplorerEnabled { get; set; }
    public bool UpdateEnabled      { get; set; }
    public bool DeleteEnabled      { get; set; }
    public bool AuditEnabled       { get; set; }
    public bool ExportEnabled      { get; set; }
}
