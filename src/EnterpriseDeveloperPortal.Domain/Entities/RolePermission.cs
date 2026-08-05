namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Associates a <see cref="Role"/> with a <see cref="Permission"/>.
/// A role can hold many permissions; a permission can belong to many roles.
/// </summary>
public class RolePermission
{
    public Guid RoleId       { get; set; }
    public Guid PermissionId { get; set; }
}
