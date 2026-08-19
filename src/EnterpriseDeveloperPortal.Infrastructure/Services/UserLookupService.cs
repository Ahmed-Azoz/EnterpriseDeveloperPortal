using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Services;

/// <summary>
/// <see cref="IUserLookupService"/> implementation backed by <see cref="AuthenticationDbContext"/>.
/// Queries <c>AspNetUsers</c> directly (read-only) rather than through <c>UserManager</c> to avoid
/// the overhead of the full Identity store API for a simple existence check.
/// </summary>
public class UserLookupService : IUserLookupService
{
    private readonly AuthenticationDbContext _db;

    public UserLookupService(AuthenticationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var id = userId.ToString();
        return await _db.Users.AsNoTracking().AnyAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<UserSummary>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.UserName)
            .Select(u => new { u.Id, u.UserName, u.Email })
            .ToListAsync(cancellationToken);

        return users
            .Select(u => new UserSummary(Guid.Parse(u.Id), u.UserName, u.Email))
            .ToList();
    }
}
