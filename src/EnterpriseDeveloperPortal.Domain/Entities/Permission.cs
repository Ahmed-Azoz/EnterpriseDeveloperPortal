namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents a fine-grained access-control permission.
/// A permission grants or denies a specific <see cref="Action"/> on a named
/// resource, optionally scoped to a project.
/// <para>
/// Permissions can be linked to a <see cref="Resource"/> entity via
/// <see cref="ResourceId"/> (preferred for new permissions) or described
/// by the legacy free-text <see cref="ResourceType"/> + <see cref="ResourceIdentifier"/>
/// pair (backward-compatible with existing data).
/// </para>
/// </summary>
public class Permission
{
    public Guid Id { get; set; }

    /// <summary>Project scope, or <see langword="null"/> for system-wide permissions.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>
    /// Optional FK to a <see cref="Resource"/> entity.
    /// When set, the resource's type and name take precedence over the
    /// legacy <see cref="ResourceType"/> / <see cref="ResourceIdentifier"/> fields.
    /// </summary>
    public Guid? ResourceId { get; set; }

    /// <summary>Free-text resource category (legacy; e.g. <c>"Table"</c>, <c>"API"</c>).</summary>
    public string ResourceType { get; set; } = null!;

    /// <summary>Free-text resource name (legacy; e.g. a table name or API path).</summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>
    /// Action this permission controls.
    /// Supported values: SELECT, UPDATE, DELETE, GET, POST, PUT, EXECUTE.
    /// </summary>
    public string Action { get; set; } = null!;

    /// <summary>Whether this permission grants or denies access. Defaults to Allow.</summary>
    public PermissionEffect Effect { get; set; } = PermissionEffect.Allow;

    /// <summary>
    /// Conflict-resolution priority. Higher integer wins.
    /// When Allow and Deny are tied at the same priority, Deny wins.
    /// </summary>
    public int Priority { get; set; } = 0;

    public string? Description { get; set; }
}
