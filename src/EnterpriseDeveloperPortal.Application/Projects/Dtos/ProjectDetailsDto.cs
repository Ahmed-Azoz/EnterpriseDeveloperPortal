namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

/// <summary>Full project details including both environments and their configurations.</summary>
public class ProjectDetailsDto
{
    public Guid                          Id           { get; set; }
    public string                        Name         { get; set; } = null!;
    public string?                       Description  { get; set; }
    public Guid                          CategoryId   { get; set; }
    public string?                       CategoryName { get; set; }
    public List<ProjectEnvironmentDto>   Environments { get; set; } = new();
}
