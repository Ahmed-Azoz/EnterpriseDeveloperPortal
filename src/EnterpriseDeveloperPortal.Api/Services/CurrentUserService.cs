using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;

namespace EnterpriseDeveloperPortal.Api.Services;

/// <summary>
/// ICurrentUserService implementation for the API project.
/// Reads identity from the current HTTP context JWT claims.
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public Guid? UserId
    {
        get
        {
            var id = _accessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? _accessor.HttpContext?.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(id, out var guid) ? guid : null;
        }
    }

    /// <summary>
    /// Returns the caller's display name when a name claim is present, falling back to the
    /// "sub" (subject) claim — i.e. the external user ID — that JwtService always emits.
    /// This ensures <c>CreatedBy</c> / <c>LastModifiedBy</c> are never null for any
    /// authenticated request even when no name claim is included in the token.
    /// </summary>
    public string? UserName =>
        _accessor.HttpContext?.User?.Identity?.Name
        ?? _accessor.HttpContext?.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
        ?? _accessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public IEnumerable<string> Permissions =>
        _accessor.HttpContext?.User?.FindAll("perm").Select(c => c.Value)
        ?? Enumerable.Empty<string>();
}
