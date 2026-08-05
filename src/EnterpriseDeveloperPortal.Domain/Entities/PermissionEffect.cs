namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Whether a permission grants or denies access.
/// When the same user has conflicting Allow and Deny permissions at equal priority,
/// Deny wins. Higher <see cref="Permission.Priority"/> overrides lower.
/// </summary>
public enum PermissionEffect
{
    Allow = 1,
    Deny  = 2,
}
