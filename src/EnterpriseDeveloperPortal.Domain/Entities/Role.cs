namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents a named authorization role.
/// Roles are used to group sets of permissions and are assigned to users via
/// the claims emitted by <c>JwtService</c>.
/// </summary>
public class Role
{
    /// <summary>Gets or sets the unique identifier for this role.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name of the role (e.g. <c>"Admin"</c>, <c>"Developer"</c>).</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional description of the role's purpose and scope.</summary>
    public string? Description { get; set; }
}
