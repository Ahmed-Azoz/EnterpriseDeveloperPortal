using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations add</c> when the tooling
/// cannot resolve the <see cref="AuthenticationDbContext"/> from the startup project's DI.
/// Not used at runtime.
/// </summary>
internal sealed class AuthenticationDbContextFactory
    : IDesignTimeDbContextFactory<AuthenticationDbContext>
{
    public AuthenticationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuthenticationDbContext>()
            .UseSqlServer(
                "Server=localhost;Database=EnterpriseDeveloperPortalDb;TrustServerCertificate=True;UserId=sa;Password=sa;MultipleActiveResultSets=true",
                sql => sql.MigrationsAssembly(typeof(AuthenticationDbContext).Assembly.FullName))
            .Options;

        return new AuthenticationDbContext(options);
    }
}
