namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Pure join table linking <see cref="RoleRecord"/> to <see cref="PermissionRecord"/>.
/// No audit columns — role-permission assignments are tracked at the application level.
/// </summary>
public class RolePermissionRecord
{
    public Guid RoleId       { get; set; }
    public Guid PermissionId { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    public RoleRecord?       Role       { get; set; }
    public PermissionRecord? Permission { get; set; }
}
