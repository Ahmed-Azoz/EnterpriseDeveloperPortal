using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.Permissions</c> table.
/// Represents a fine-grained access-control rule: a specific <see cref="Action"/> on a named
/// resource type/identifier, optionally scoped to a project.
/// </summary>
public class PermissionRecord : BaseEntity<Guid>
{
    /// <summary>Gets or sets the project this permission is scoped to, or <see langword="null"/> for system-wide permissions.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the resource type (e.g. <c>"Project"</c>, <c>"Table"</c>, <c>"API"</c>).</summary>
    public string ResourceType { get; set; } = null!;

    /// <summary>Gets or sets the specific resource identifier (e.g. database name, table name, or API path).</summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>Gets or sets the permitted action (e.g. <c>"Read"</c>, <c>"Write"</c>, <c>"Execute"</c>).</summary>
    public string Action { get; set; } = null!;

    /// <summary>Gets or sets an optional description explaining the purpose of this permission.</summary>
    public string? Description { get; set; }
}
