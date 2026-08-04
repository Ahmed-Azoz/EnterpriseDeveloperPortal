namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Pluggable authentication abstraction.
/// Controllers and services must depend only on this interface — they must
/// never know which concrete provider (Local Identity, Company SSO, etc.) is active.
/// The active provider is selected at startup via <c>Authentication:Provider</c> in appsettings.json.
/// </summary>
public interface IAuthenticationProvider
{
    /// <summary>
    /// Validates <paramref name="username"/> / <paramref name="password"/> and,
    /// on success, returns a <see cref="AuthResult"/> whose <c>Principal</c> is
    /// ready for <c>HttpContext.SignInAsync</c>.
    /// </summary>
    Task<AuthResult> LoginAsync(string username, string password);

    /// <summary>
    /// Creates a new user account.
    /// On success, returns a <see cref="AuthResult"/> whose <c>Principal</c> may be
    /// used to sign the user in immediately without a second login round-trip.
    /// </summary>
    Task<AuthResult> RegisterAsync(string username, string email, string password);

    /// <summary>
    /// Performs any provider-level sign-out work (e.g. remote session invalidation,
    /// token revocation).  Removal of the browser cookie is always the controller's
    /// responsibility and must happen regardless of what this method does.
    /// </summary>
    Task SignOutAsync();
}
