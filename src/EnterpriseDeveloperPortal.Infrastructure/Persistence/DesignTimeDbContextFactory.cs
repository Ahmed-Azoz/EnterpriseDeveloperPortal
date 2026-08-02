using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so EF tools can create the ApplicationDbContext without relying on the Startup project.
/// It reads the connection string from the environment variable "ConnectionStrings__DefaultConnection" or
/// falls back to a sensible LocalDB connection string for development.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>();

        // Try environment variable first
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        // If not provided, attempt to read startup project's appsettings.Development.json
        if (string.IsNullOrWhiteSpace(conn))
        {
            try
            {
                // Working directory for dotnet-ef is typically the startup project's folder
                var basePath = Directory.GetCurrentDirectory();
                var settingsPath = Path.Combine(basePath, "appsettings.Development.json");
                if (!File.Exists(settingsPath))
                {
                    // also try parent
                    settingsPath = Path.Combine(basePath, "..", "src", "EnterpriseDeveloperPortal.Api", "appsettings.Development.json");
                }

                if (File.Exists(settingsPath))
                {
                    var json = File.ReadAllText(settingsPath);
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) && cs.TryGetProperty("DefaultConnection", out var def))
                    {
                        conn = def.GetString();
                    }
                }
            }
            catch
            {
                // ignore and fallback to LocalDB
            }
        }

        if (string.IsNullOrWhiteSpace(conn))
        {
            // fallback to LocalDB for development
            conn = "Server=(localdb)\\mssqllocaldb;Database=EnterpriseDeveloperPortal.Dev;Trusted_Connection=True;MultipleActiveResultSets=true";
        }

        builder.UseSqlServer(conn, b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
        return new ApplicationDbContext(builder.Options);
    }
}
