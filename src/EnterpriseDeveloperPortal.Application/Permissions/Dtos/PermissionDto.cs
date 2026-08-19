namespace EnterpriseDeveloperPortal.Application.Permissions.Dtos;

/// <summary>
/// Data-transfer object that represents a fine-grained access-control permission returned by query handlers.
/// </summary>
public class PermissionDto
{
    /// <summary>Gets or sets the unique identifier of the permission.</summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the direct owner of this permission (a specific Identity user),
    /// or <see langword="null"/> for role-assignable/system-wide permissions.
    /// </summary>
    public Guid? SubjectUserId { get; set; }

    /// <summary>Gets or sets the project scope, or <see langword="null"/> for system-wide permissions.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the optional FK to a discovered Resource.</summary>
    public Guid? ResourceId { get; set; }

    /// <summary>Gets or sets the resource type (e.g. <c>"Table"</c>, <c>"API"</c>).</summary>
    public string ResourceType { get; set; } = null!;

    /// <summary>Gets or sets the specific resource identifier.</summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>Gets or sets the permitted action (e.g. <c>"SELECT"</c>).</summary>
    public string Action { get; set; } = null!;

    /// <summary>Gets or sets whether this permission Allows (1) or Denies (2) access.</summary>
    public int Effect { get; set; }

    /// <summary>Gets or sets the conflict-resolution priority. Higher wins.</summary>
    public int Priority { get; set; }

    /// <summary>Gets or sets an optional description of the permission's purpose.</summary>
    public string? Description { get; set; }
}
