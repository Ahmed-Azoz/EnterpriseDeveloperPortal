using System.Security.Claims;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Authentication provider backed by ASP.NET Core Identity.
/// Uses <see cref="UserManager{TUser}"/> for all user-management operations so that
/// password hashing, validation, and lockout are handled by the Identity framework.
/// <para>
/// Cookie issuance and removal are deliberately left to the controller — this class
/// is concerned only with identity verification and claim assembly.
/// </para>
/// </summary>
internal sealed class LocalIdentityProvider : IAuthenticationProvider
{
    private readonly UserManager<IdentityUser>      _userManager;
    private readonly ILogger<LocalIdentityProvider> _logger;

    /// <inheritdoc cref="LocalIdentityProvider"/>
    public LocalIdentityProvider(
        UserManager<IdentityUser>      userManager,
        ILogger<LocalIdentityProvider> logger)
    {
        _userManager = userManager;
        _logger      = logger;
    }

    /// <inheritdoc />
    public async Task<AuthResult> LoginAsync(string username, string password)
    {
        var user = await _userManager.FindByNameAsync(username);
        if (user is null)
        {
            _logger.LogWarning("Login failed: user {Username} not found.", username);
            return AuthResult.Failure("Invalid username or password.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, password);
        if (!passwordValid)
        {
            _logger.LogWarning("Login failed: incorrect password for user {Username}.", username);
            return AuthResult.Failure("Invalid username or password.");
        }

        var roles     = await _userManager.GetRolesAsync(user);
        var principal = BuildPrincipal(user, roles);

        _logger.LogInformation(
            "User {Username} authenticated successfully via LocalIdentityProvider.", username);

        return AuthResult.Success(principal);
    }

    /// <inheritdoc />
    public async Task<AuthResult> RegisterAsync(string username, string email, string password)
    {
        var user   = new IdentityUser { UserName = username, Email = email };
        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            _logger.LogWarning(
                "Registration failed for user {Username}: {Errors}", username, errors);
            return AuthResult.Failure(errors);
        }

        var roles     = await _userManager.GetRolesAsync(user);
        var principal = BuildPrincipal(user, roles);

        _logger.LogInformation(
            "User {Username} registered successfully via LocalIdentityProvider.", username);

        return AuthResult.Success(principal);
    }

    /// <inheritdoc />
    public Task SignOutAsync()
    {
        // No provider-level state to clear for local Identity.
        // Cookie removal is handled by the controller via HttpContext.SignOutAsync().
        return Task.CompletedTask;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static ClaimsPrincipal BuildPrincipal(IdentityUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name,           user.UserName ?? string.Empty),
        };

        if (user.Email is not null)
            claims.Add(new Claim(ClaimTypes.Email, user.Email));

        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "LocalIdentity",
            nameType:           ClaimTypes.Name,
            roleType:           ClaimTypes.Role);

        return new ClaimsPrincipal(identity);
    }
}
