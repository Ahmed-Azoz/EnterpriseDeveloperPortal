using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>EF Core persistence entity for <see cref="Domain.Entities.ProjectEnvironment"/>.</summary>
public class ProjectEnvironment : AuditableEntity<Guid>
{
    public Guid            ProjectId       { get; set; }
    public Project         Project         { get; set; } = null!;
    public EnvironmentType EnvironmentType { get; set; }
    public string          Name            { get; set; } = null!;
    public bool            IsActive        { get; set; }

    // 1-to-1 dependent entities (null until first saved)
    public ProjectDatabaseConnection? DatabaseConnection { get; set; }
    public ProjectApiConfiguration?   ApiConfiguration   { get; set; }
    public ProjectFeature?            Features           { get; set; }
}
