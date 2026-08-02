using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class ProjectIntegration : AuditableEntity<Guid>
{
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string IntegrationType { get; set; } = null!;
    public string? ConfigurationJson { get; set; }
}
