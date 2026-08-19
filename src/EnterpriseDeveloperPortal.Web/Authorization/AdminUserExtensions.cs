using System.Security.Claims;

namespace EnterpriseDeveloperPortal.Web.Authorization;

/// <summary>
/// Centralizes the "is this caller an Admin?" check so the navigation menu and any
/// controller-level UI-scoping logic stay consistent with the server-side authorization
/// behavior already implemented by <c>AuthorizationEngine</c> (which special-cases the
/// literal "admin" username) and the "AdminOnly" policy (which requires the "Admin" role
/// claim emitted by JwtService / LocalIdentityProvider).
/// </summary>
public static class AdminUserExtensions
{
    /// <summary>
    /// Returns true when the current principal is an Admin — either via the "Admin" role
    /// claim (used by the "AdminOnly" authorization policy) or the special-cased literal
    /// "admin" username (used by AuthorizationEngine's administrator override).
    /// This does NOT replace or bypass any existing authorization check; it is only used
    /// to decide what to show/scope in the UI.
    /// </summary>
    public static bool IsAdmin(this ClaimsPrincipal? user)
    {
        if (user?.Identity is null || !user.Identity.IsAuthenticated)
            return false;

        if (user.IsInRole("Admin"))
            return true;

        var userName = user.Identity.Name
            ?? user.FindFirst(ClaimTypes.Name)?.Value;

        return string.Equals(userName, "admin", StringComparison.OrdinalIgnoreCase);
    }
}
