namespace EnterpriseDeveloperPortal.Application.Permissions.Dtos;

/// <summary>
/// Data-transfer object that represents a fine-grained access-control permission returned by query handlers.
/// </summary>
public class PermissionDto
{
    /// <summary>Gets or sets the unique identifier of the permission.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the project scope, or <see langword="null"/> for system-wide permissions.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the resource type (e.g. <c>"Table"</c>, <c>"API"</c>).</summary>
    public string ResourceType { get; set; } = null!;

    /// <summary>Gets or sets the specific resource identifier.</summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>Gets or sets the permitted action (e.g. <c>"Read"</c>).</summary>
    public string Action { get; set; } = null!;

    /// <summary>Gets or sets an optional description of the permission's purpose.</summary>
    public string? Description { get; set; }
}
