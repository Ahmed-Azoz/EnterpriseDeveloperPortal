using System.Security.Claims;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;

namespace EnterpriseDeveloperPortal.Api.Services;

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
                     ?? _accessor.HttpContext?.User?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
            if (Guid.TryParse(id, out var guid)) return guid;
            return null;
        }
    }

    public string? UserName => _accessor.HttpContext?.User?.Identity?.Name;

    public IEnumerable<string> Permissions => _accessor.HttpContext?.User?.FindAll("perm").Select(c => c.Value) ?? Enumerable.Empty<string>();
}
