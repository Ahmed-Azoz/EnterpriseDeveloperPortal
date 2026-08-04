using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Dedicated <see cref="Microsoft.EntityFrameworkCore.DbContext"/> for ASP.NET Core Identity tables.
/// Kept separate from <see cref="Persistence.ApplicationDbContext"/> so that Identity
/// migrations are tracked independently of domain-model migrations.
/// </summary>
public sealed class AuthenticationDbContext : IdentityDbContext<IdentityUser>
{
    /// <inheritdoc />
    public AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options)
        : base(options) { }
}
