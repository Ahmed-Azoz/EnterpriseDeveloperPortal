namespace EnterpriseDeveloperPortal.Application.Authorization.Interfaces;

/// <summary>
/// Computes the set of project IDs a specific (non-admin) user is authorized to see,
/// based on the existing enterprise permission model (project-scoped roles, direct
/// permission assignments, and direct user + project permissions). This is used only to
/// scope what the UI displays (Dashboard, Projects list) — it never overrides or bypasses
/// <see cref="IAuthorizationEngine"/>, which remains the sole source of truth for whether
/// a specific operation on a specific resource is allowed.
/// </summary>
public interface IAuthorizedProjectsService
{
    /// <summary>
    /// Returns the distinct project IDs the given user can access via any existing
    /// permission path (project-scoped role membership, direct permission assignment,
    /// or a direct user+project permission grant).
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetAuthorizedProjectIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
