namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Represents one of the two fixed environments (Production / Pre-Production) that belong to a
/// <see cref="Project"/>.  Each environment owns its own database connection, API configuration,
/// and feature-flag set.
/// </summary>
public class ProjectEnvironment
{
    public Guid            Id              { get; set; }
    public Guid            ProjectId       { get; set; }
    public EnvironmentType EnvironmentType { get; set; }
    public string          Name            { get; set; } = null!;
    public bool            IsActive        { get; set; }

    // Owned configuration (null until saved for the first time)
    public ProjectDatabaseConnection? DatabaseConnection { get; set; }
    public ProjectApiConfiguration?   ApiConfiguration   { get; set; }
    public ProjectFeature?            Features           { get; set; }
}
