namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

public class ProjectIntegrationDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string IntegrationType { get; set; } = null!;
    public string? ConfigurationJson { get; set; }
}
