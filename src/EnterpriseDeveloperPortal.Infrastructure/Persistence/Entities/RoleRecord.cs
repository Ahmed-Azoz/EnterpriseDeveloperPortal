using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.Roles</c> table.
/// Roles are used to group permissions and are surfaced as JWT role claims by <c>JwtService</c>.
/// </summary>
public class RoleRecord : BaseEntity<Guid>
{
    /// <summary>
    /// Optional project scope. Null means this is a legacy/global role (unchanged behavior);
    /// a non-null value scopes the role, its name-uniqueness, and its permissions to that project.
    /// </summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the role name (e.g. <c>"Admin"</c>, <c>"Developer"</c>).</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional description of the role's purpose.</summary>
    public string? Description { get; set; }
}
