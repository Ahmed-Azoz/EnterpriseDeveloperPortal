using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity that maps to the <c>cfg.Permissions</c> table.
/// Represents a fine-grained access-control rule.
/// </summary>
public class PermissionRecord : BaseEntity<Guid>
{
    /// <summary>
    /// Optional direct owner of this permission (a specific Identity user).
    /// When set, this permission is a direct User + Project + Table + Action grant.
    /// When null, behaves as before (role-assignable / project-wide).
    /// </summary>
    public Guid?  SubjectUserId      { get; set; }

    /// <summary>Project scope; null = system-wide.</summary>
    public Guid?  ProjectId          { get; set; }

    /// <summary>Optional FK to a <see cref="ResourceRecord"/> (preferred for new permissions).</summary>
    public Guid?  ResourceId         { get; set; }

    /// <summary>Free-text resource category (legacy; required for backward compat).</summary>
    public string ResourceType       { get; set; } = null!;

    /// <summary>Free-text resource identifier (legacy; required for backward compat).</summary>
    public string ResourceIdentifier { get; set; } = null!;

    /// <summary>Action string: SELECT, UPDATE, DELETE, GET, POST, PUT, EXECUTE.</summary>
    public string Action             { get; set; } = null!;

    /// <summary>Allow (1) or Deny (2). Stored as int.</summary>
    public int    Effect             { get; set; } = (int)PermissionEffect.Allow;

    /// <summary>Conflict-resolution priority. Higher wins.</summary>
    public int    Priority           { get; set; } = 0;

    public string? Description       { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────
    public ResourceRecord?                        Resource    { get; set; }
    public ICollection<RolePermissionRecord>      RoleLinks   { get; set; } = new List<RolePermissionRecord>();
    public ICollection<PermissionAssignmentRecord> Assignments { get; set; } = new List<PermissionAssignmentRecord>();
}
