using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Design-time factory used by EF Core tooling (<c>dotnet ef</c> and Visual Studio PMC).
/// Resolves the connection string without depending on a running host or any specific
/// startup project.  Resolution order:
/// <list type="number">
///   <item>Environment variable <c>ConnectionStrings__DefaultConnection</c></item>
///   <item><c>appsettings.json</c> + <c>appsettings.Development.json</c> found in the
///         Web project folder, located by probing paths relative to the working directory.</item>
/// </list>
/// </summary>
internal sealed class AuthenticationDbContextFactory
    : IDesignTimeDbContextFactory<AuthenticationDbContext>
{
    public AuthenticationDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(conn))
            conn = TryReadFromWebProject();

        if (string.IsNullOrWhiteSpace(conn))
            throw new InvalidOperationException(
                "No SQL Server connection string found for design-time migrations. " +
                "Set the 'ConnectionStrings__DefaultConnection' environment variable, or ensure " +
                "appsettings.json / appsettings.Development.json exists in the Web project folder " +
                "with a valid 'ConnectionStrings:DefaultConnection' value.");

        var options = new DbContextOptionsBuilder<AuthenticationDbContext>()
            .UseSqlServer(conn,
                sql => sql.MigrationsAssembly(typeof(AuthenticationDbContext).Assembly.FullName))
            .Options;

        return new AuthenticationDbContext(options);
    }

    /// <summary>
    /// Probes several paths relative to the current working directory to locate the
    /// Web project folder, then builds an <see cref="IConfiguration"/> from its
    /// appsettings files.  The CWD varies by invocation:
    /// <list type="bullet">
    ///   <item>Visual Studio PMC → CWD = startup project (Web)</item>
    ///   <item><c>dotnet ef</c> from solution root → CWD = solution root</item>
    ///   <item><c>dotnet ef</c> from Infrastructure project → CWD = Infrastructure folder</item>
    /// </list>
    /// </summary>
    private static string? TryReadFromWebProject()
    {
        const string webProject = "EnterpriseDeveloperPortal.Web";
        var cwd = Directory.GetCurrentDirectory();

        var candidates = new[]
        {
            cwd,                                                         // PMC / already in Web
            Path.Combine(cwd, "src", webProject),                       // from solution root
            Path.Combine(cwd, "..", webProject),                        // from sibling project
            Path.Combine(cwd, "..", "src", webProject),                 // from Infrastructure
        };

        foreach (var candidate in candidates)
        {
            var resolved = Path.GetFullPath(candidate);
            if (!Directory.Exists(resolved))
                continue;

            if (!File.Exists(Path.Combine(resolved, "appsettings.json")))
                continue;

            try
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(resolved)
                    .AddJsonFile("appsettings.json",             optional: true, reloadOnChange: false)
                    .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
                    .AddEnvironmentVariables()
                    .Build();

                var value = config.GetConnectionString("DefaultConnection");
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    $"[AuthenticationDbContextFactory] Warning: could not read config from '{resolved}': {ex.Message}");
            }
        }

        return null;
    }
}
