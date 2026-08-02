using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseDeveloperPortal.Api.Security;

/// <summary>
/// ITokenService implementation for the API project.
/// Issues signed JWT tokens with standard sub/jti claims, per-permission "perm" claims,
/// and — when the caller holds the "Admin" permission — a ClaimTypes.Role("Admin") claim
/// so that the "AdminOnly" authorization policy is satisfied.
/// </summary>
public class JwtService : ITokenService
{
    private readonly JwtSettings _settings;

    /// <summary>Initialises the service with bound JWT configuration.</summary>
    public JwtService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    /// <inheritdoc />
    public string CreateToken(Guid externalUserId, IEnumerable<string> permissions)
    {
        var permissionList = permissions?.ToList() ?? new List<string>();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, externalUserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(permissionList.Select(p => new Claim("perm", p)));

        // Emit the standard role claim when the caller holds the "Admin" permission so the
        // "AdminOnly" authorization policy (RequireRole("Admin")) is satisfied.
        if (permissionList.Any(p => string.Equals(p, "Admin", StringComparison.OrdinalIgnoreCase)))
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));

        var key     = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var creds   = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer:             _settings.Issuer,
            audience:           _settings.Audience,
            claims:             claims,
            expires:            expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
