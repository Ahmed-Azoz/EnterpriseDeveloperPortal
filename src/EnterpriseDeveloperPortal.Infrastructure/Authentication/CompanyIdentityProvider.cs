using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Stub authentication provider that will authenticate against the company's
/// internal User Service once that integration is available.
/// <para>
/// All operations currently return an informative failure so that the provider
/// can be selected via <c>Authentication:Provider = "Company"</c> in appsettings.json
/// without crashing the application.
/// </para>
/// </summary>
internal sealed class CompanyIdentityProvider : IAuthenticationProvider
{
    private readonly ILogger<CompanyIdentityProvider> _logger;

    /// <inheritdoc cref="CompanyIdentityProvider"/>
    public CompanyIdentityProvider(ILogger<CompanyIdentityProvider> logger)
        => _logger = logger;

    /// <inheritdoc />
    public Task<AuthResult> LoginAsync(string username, string password)
    {
        _logger.LogWarning(
            "CompanyIdentityProvider: login attempted for {Username} — provider not yet implemented.",
            username);

        return Task.FromResult(
            AuthResult.Failure(
                "Company authentication is not yet configured. Please contact your administrator."));
    }

    /// <inheritdoc />
    public Task<AuthResult> RegisterAsync(string username, string email, string password)
    {
        _logger.LogWarning(
            "CompanyIdentityProvider: registration attempted for {Username} — provider not yet implemented.",
            username);

        return Task.FromResult(
            AuthResult.Failure(
                "Self-registration is not available through the company provider. " +
                "Contact your administrator to request access."));
    }

    /// <inheritdoc />
    public Task SignOutAsync()
    {
        // Future: call the company's session-invalidation or token-revocation endpoint here.
        return Task.CompletedTask;
    }
}
