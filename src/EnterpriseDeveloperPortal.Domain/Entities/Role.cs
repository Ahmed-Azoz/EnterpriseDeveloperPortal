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

    /// <summary>
    /// Gets or sets the Project this role is scoped to. A role with <c>null</c> ProjectId is a
    /// legacy/global role (matches by name across all projects, preserving pre-Priority-9
    /// behavior). A role with a ProjectId set is scoped to that single project: its
    /// permissions must all belong to the same project, and its name only needs to be
    /// unique within that project.
    /// </summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Gets or sets the display name of the role (e.g. <c>"Admin"</c>, <c>"Developer"</c>).</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets an optional description of the role's purpose and scope.</summary>
    public string? Description { get; set; }
}
