using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseDeveloperPortal.Web.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Unit tests that verify JwtService emits (and omits) the ClaimTypes.Role claim so the
/// "AdminOnly" authorization policy is satisfied only for users with the "Admin" permission.
/// </summary>
public class JwtRoleClaimTests
{
    private const string TestSecret  = "unit-test-secret-must-be-at-least-32-chars!";
    private const string TestIssuer  = "TestIssuer";
    private const string TestAudience = "TestAudience";

    private static JwtService BuildService() => new(Options.Create(new JwtSettings
    {
        Secret        = TestSecret,
        Issuer        = TestIssuer,
        Audience      = TestAudience,
        ExpiryMinutes = 30
    }));

    private static IEnumerable<Claim> DecodeToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var parsed  = handler.ReadJwtToken(token);
        return parsed.Claims;
    }

    [Fact(DisplayName = "Admin permission produces ClaimTypes.Role('Admin')")]
    public void CreateToken_WithAdminPermission_EmitsRoleClaim()
    {
        var svc   = BuildService();
        var token = svc.CreateToken(Guid.NewGuid(), new[] { "Admin", "Read" });
        var claims = DecodeToken(token);

        // ClaimTypes.Role serialises as "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
        // but JwtSecurityTokenHandler maps it to the short name "role" in the serialised JWT.
        var roleClaims = claims.Where(c =>
            c.Type == ClaimTypes.Role ||
            c.Type == "role" ||
            c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
            .ToList();

        Assert.True(roleClaims.Any(c => c.Value == "Admin"),
            "Expected a role claim with value 'Admin' when 'Admin' is in permissions.");
    }

    [Fact(DisplayName = "Missing Admin permission does not produce a role claim")]
    public void CreateToken_WithoutAdminPermission_OmitsRoleClaim()
    {
        var svc    = BuildService();
        var token  = svc.CreateToken(Guid.NewGuid(), new[] { "Read", "Write" });
        var claims = DecodeToken(token);

        var hasAdminRole = claims.Any(c =>
            (c.Type == ClaimTypes.Role ||
             c.Type == "role" ||
             c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role") &&
            c.Value == "Admin");

        Assert.False(hasAdminRole,
            "Expected no 'Admin' role claim when 'Admin' is absent from permissions.");
    }

    [Fact(DisplayName = "Empty permission list produces no role claim")]
    public void CreateToken_WithEmptyPermissions_OmitsRoleClaim()
    {
        var svc    = BuildService();
        var token  = svc.CreateToken(Guid.NewGuid(), Array.Empty<string>());
        var claims = DecodeToken(token);

        var hasRole = claims.Any(c =>
            c.Type == ClaimTypes.Role ||
            c.Type == "role" ||
            c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");

        Assert.False(hasRole, "Expected no role claims when permissions list is empty.");
    }

    [Fact(DisplayName = "Permission matching for 'Admin' is case-insensitive")]
    public void CreateToken_WithMixedCaseAdminPermission_EmitsRoleClaim()
    {
        var svc    = BuildService();
        var token  = svc.CreateToken(Guid.NewGuid(), new[] { "admin" });
        var claims = DecodeToken(token);

        var hasAdminRole = claims.Any(c =>
            (c.Type == ClaimTypes.Role ||
             c.Type == "role" ||
             c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role") &&
            c.Value == "Admin");

        Assert.True(hasAdminRole,
            "Role claim matching should be case-insensitive so 'admin' grants the Admin role.");
    }
}
