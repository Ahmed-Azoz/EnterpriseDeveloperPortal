using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;

namespace EnterpriseDeveloperPortal.Web.Services;

/// <summary>
/// ICurrentUserService implementation for the Web project.
/// Reads claims from the current HTTP context — a presentation-layer concern.
/// Duplicated here so Web has no compile dependency on the Api project.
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
    /// Returns the authenticated caller's display name when available, falling back to the
    /// "sub" (subject) claim value — i.e. the external user ID — that JwtService always emits.
    /// This ensures audit fields (<c>CreatedBy</c> / <c>LastModifiedBy</c>) are never null
    /// for any authenticated request even when no name claim is present in the token.
    /// </summary>
    public string? UserName =>
        _accessor.HttpContext?.User?.Identity?.Name          // set when a "name" claim is present
        ?? _accessor.HttpContext?.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
        ?? _accessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public IEnumerable<string> Permissions =>
        _accessor.HttpContext?.User?.FindAll("perm").Select(c => c.Value)
        ?? Enumerable.Empty<string>();
}
