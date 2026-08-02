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

    public string? UserName => _accessor.HttpContext?.User?.Identity?.Name;

    public IEnumerable<string> Permissions =>
        _accessor.HttpContext?.User?.FindAll("perm").Select(c => c.Value)
        ?? Enumerable.Empty<string>();
}
