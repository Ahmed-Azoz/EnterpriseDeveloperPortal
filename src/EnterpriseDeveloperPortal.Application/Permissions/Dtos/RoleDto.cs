namespace EnterpriseDeveloperPortal.Application.Permissions.Dtos;

/// <summary>
/// Data-transfer object that represents an authorization role returned by query handlers.
/// </summary>
public class RoleDto
{
    /// <summary>Gets or sets the unique identifier of the role.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the project this role is scoped to. Null for legacy/global roles.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the display name of the project this role is scoped to, if any.</summary>
    public string? ProjectName { get; set; }

    /// <summary>Gets or sets the display name of the role (e.g. <c>"Admin"</c>, <c>"Developer"</c>).</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional description of the role's purpose.</summary>
    public string? Description { get; set; }
}
