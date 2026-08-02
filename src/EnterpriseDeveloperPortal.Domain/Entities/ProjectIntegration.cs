namespace EnterpriseDeveloperPortal.Domain.Entities;

public class ProjectIntegration
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }

    public string IntegrationType { get; set; } = null!;
    public string? ConfigurationJson { get; set; }

    // Audit fields can be mapped from persistence side
}
