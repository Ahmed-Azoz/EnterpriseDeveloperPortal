namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.UserRoles</c> table.
/// Assigns a project-scoped <see cref="RoleRecord"/> to a specific Identity user, independent
/// of ASP.NET Core Identity's own (global, name-based) role claims. This is what makes it
/// possible for two different projects to each have their own "Order Viewer" role without
/// colliding, and for a user's role membership to be scoped per project.
/// </summary>
public class UserRoleRecord : BaseEntity<Guid>
{
    /// <summary>
    /// The Identity user's primary key (from <c>AspNetUsers.Id</c>).
    /// </summary>
    public Guid UserId { get; set; }

    public Guid RoleId { get; set; }

    // ── Navigation ──────────────────────────────────────────────
    public RoleRecord? Role { get; set; }
}
