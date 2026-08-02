using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so EF tools can create the ApplicationDbContext without relying on the
/// startup project. It reads the connection string from the environment variable
/// <c>ConnectionStrings__DefaultConnection</c>, then tries to parse
/// <c>appsettings.Development.json</c> in the working directory (or the API project folder).
/// If no valid connection string is found it throws an <see cref="InvalidOperationException"/>
/// with actionable guidance rather than silently falling back to a hard-coded LocalDB string.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // 1. Environment variable (preferred — works in CI and Replit).
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        // 2. appsettings.Development.json alongside the current working directory.
        if (string.IsNullOrWhiteSpace(conn))
            conn = TryReadFromAppsettings();

        if (string.IsNullOrWhiteSpace(conn))
        {
            throw new InvalidOperationException(
                "No SQL Server connection string found for design-time migrations. " +
                "Set the environment variable 'ConnectionStrings__DefaultConnection', " +
                "or add the connection string to " +
                "'src/EnterpriseDeveloperPortal.Api/appsettings.Development.json' " +
                "under the 'ConnectionStrings:DefaultConnection' key.");
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(conn, b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName))
            .Options;

        return new ApplicationDbContext(options);
    }

    private static string? TryReadFromAppsettings()
    {
        // Probe up to two candidate paths: the CWD and the API project folder.
        var basePath = Directory.GetCurrentDirectory();
        var candidates = new[]
        {
            Path.Combine(basePath, "appsettings.Development.json"),
            Path.Combine(basePath, "..", "src", "EnterpriseDeveloperPortal.Api", "appsettings.Development.json"),
        };

        foreach (var path in candidates)
        {
            if (!File.Exists(path))
                continue;

            try
            {
                var json = File.ReadAllText(path);
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                    cs.TryGetProperty("DefaultConnection", out var def))
                {
                    var value = def.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }
            catch (Exception ex)
            {
                // Log a warning instead of silently swallowing; the caller will throw if no
                // valid connection string is ultimately found.
                Console.Error.WriteLine(
                    $"[DesignTimeDbContextFactory] Warning: could not read '{path}': {ex.Message}");
            }
        }

        return null;
    }
}
