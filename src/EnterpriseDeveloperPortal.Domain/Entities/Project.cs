namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents a developer project tracked in the portal.
/// Projects are grouped under a <see cref="Category"/> and can have associated
/// <see cref="ProjectIntegration"/> entries.
/// </summary>
public class Project
{
    /// <summary>Gets or sets the unique identifier for this project.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name of the project.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable description of the project.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the ID of the <see cref="Category"/> this project belongs to.</summary>
    public Guid CategoryId { get; set; }
}
