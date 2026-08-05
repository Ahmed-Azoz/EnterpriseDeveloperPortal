namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Directly assigns a <see cref="Permission"/> to a specific user,
/// bypassing role membership. Use sparingly — prefer role-based grants.
/// </summary>
public class PermissionAssignment
{
    public Guid Id { get; set; }

    /// <summary>
    /// The Identity user ID (from <c>AspNetUsers.Id</c>, resolved via
    /// <c>ICurrentUserService.UserId</c>) who receives this direct grant.
    /// </summary>
    public Guid SubjectUserId { get; set; }

    public Guid PermissionId { get; set; }
}
