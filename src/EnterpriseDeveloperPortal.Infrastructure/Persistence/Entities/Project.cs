using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

public class Project : AuditableEntity<Guid>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<ProjectIntegration> Integrations { get; set; } = new List<ProjectIntegration>();
}
