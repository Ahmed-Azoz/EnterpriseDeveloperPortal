namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.PermissionAssignments</c> table.
/// Directly grants a permission to a specific user, bypassing role membership.
/// </summary>
public class PermissionAssignmentRecord : BaseEntity<Guid>
{
    /// <summary>
    /// The Identity user's primary key (from <c>AspNetUsers.Id</c>),
    /// resolved from the <c>NameIdentifier</c> claim via <c>ICurrentUserService.UserId</c>.
    /// </summary>
    public Guid SubjectUserId { get; set; }

    public Guid PermissionId { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    public PermissionRecord? Permission { get; set; }
}
