using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

public class ProjectEnvironmentDto
{
    public Guid            Id              { get; set; }
    public Guid            ProjectId       { get; set; }
    public EnvironmentType EnvironmentType { get; set; }
    public string          Name            { get; set; } = null!;
    public bool            IsActive        { get; set; }

    public ProjectDatabaseConnectionDto? DatabaseConnection { get; set; }
    public ProjectApiConfigurationDto?   ApiConfiguration   { get; set; }
    public ProjectFeatureDto?            Features           { get; set; }
}
