namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

/// <summary>
/// Data-transfer object that represents a project category returned by query handlers.
/// </summary>
public class CategoryDto
{
    /// <summary>Gets or sets the unique identifier of the category.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name of the category.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable description of the category.</summary>
    public string? Description { get; set; }
}
