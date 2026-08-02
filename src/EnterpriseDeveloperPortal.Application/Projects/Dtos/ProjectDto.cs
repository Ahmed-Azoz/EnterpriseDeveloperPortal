namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

/// <summary>
/// Data-transfer object that represents a project returned by query and command handlers.
/// </summary>
public class ProjectDto
{
    /// <summary>Gets or sets the unique identifier of the project.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name of the project.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable description of the project.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the ID of the category this project belongs to.</summary>
    public Guid CategoryId { get; set; }
}
