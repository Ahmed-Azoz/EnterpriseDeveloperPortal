namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity representing the assignment of a project-scoped <see cref="Role"/> to a
/// specific user. This is distinct from ASP.NET Core Identity's own global role claims, and is
/// what allows "Role inside one Project" semantics: the same user can hold different roles in
/// different projects, and the same role name can exist independently per project.
/// </summary>
public class UserRole
{
    public Guid Id { get; set; }

    /// <summary>Gets or sets the Identity user this role is assigned to.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the role being assigned.</summary>
    public Guid RoleId { get; set; }
}
