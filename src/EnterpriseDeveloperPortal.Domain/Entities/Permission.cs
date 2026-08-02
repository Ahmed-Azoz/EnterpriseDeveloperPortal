namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents a fine-grained access-control permission.
/// A permission grants a specific <see cref="Action"/> (e.g. <c>"Read"</c>) on a
/// named resource type/identifier combination, optionally scoped to a <see cref="Project"/>.
/// </summary>
public class Permission
{
    /// <summary>Gets or sets the unique identifier for this permission.</summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the project this permission is scoped to, or <see langword="null"/> for
    /// system-level permissions that apply across all projects.
    /// </summary>
    public Guid? ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the type of resource this permission controls
    /// (e.g. <c>"Project"</c>, <c>"Database"</c>, <c>"Table"</c>, <c>"Column"</c>, <c>"API"</c>).
    /// </summary>
    public string ResourceType { get; set; } = null!;

    /// <summary>
    /// Gets or sets the specific resource instance this permission applies to
    /// (e.g. a database name, table name, or API path).
    /// </summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>
    /// Gets or sets the action being permitted (e.g. <c>"Read"</c>, <c>"Write"</c>, <c>"Execute"</c>).
    /// </summary>
    public string Action { get; set; } = null!;

    /// <summary>Gets or sets an optional description explaining the purpose of this permission.</summary>
    public string? Description { get; set; }
}
