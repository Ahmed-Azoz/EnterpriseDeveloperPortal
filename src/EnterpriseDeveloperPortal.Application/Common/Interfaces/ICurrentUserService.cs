namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Provides information about the current authenticated user extracted from the HTTP context.
/// Implementations should be lightweight and registered as scoped.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Gets the external user identifier if available.
    /// </summary>
    Guid? UserId { get; }

    /// <summary>
    /// Gets the user name or subject claim value.
    /// </summary>
    string? UserName { get; }

    /// <summary>
    /// Gets the permission claims for the current user.
    /// </summary>
    IEnumerable<string> Permissions { get; }
}
