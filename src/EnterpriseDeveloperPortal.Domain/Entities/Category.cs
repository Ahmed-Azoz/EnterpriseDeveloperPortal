namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that groups related <see cref="Project"/> instances under a named category.
/// </summary>
public class Category
{
    /// <summary>Gets or sets the unique identifier for this category.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name of the category.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable description of the category's purpose.</summary>
    public string? Description { get; set; }
}
