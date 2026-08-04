using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Authentication;

/// <summary>
/// Seeds the default administrator account and required roles on first startup.
/// Idempotent — safe to call on every application start.
/// </summary>
public static class IdentitySeeder
{
    private const string AdminUserName = "admin";
    private const string AdminEmail    = "admin@enterprise.local";
    private const string AdminPassword = "Admin@123";
    private const string AdminRole     = "Admin";

    /// <summary>
    /// Applies any pending Identity migrations and ensures the default admin
    /// account exists.  Must be called after the host is built and before
    /// <c>app.Run()</c>.  Failures are logged as warnings — the application
    /// continues running so that non-database features remain available.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope  = services.CreateScope();
        var       logger = scope.ServiceProvider
                               .GetRequiredService<ILogger<AuthenticationDbContext>>();
        try
        {
            var db          = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Apply any pending Identity migrations automatically.
            await db.Database.MigrateAsync();

            // ── Ensure the Admin role exists ───────────────────────────────────
            if (!await roleManager.RoleExistsAsync(AdminRole))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(AdminRole));
                if (!roleResult.Succeeded)
                {
                    logger.LogError(
                        "Identity seeding: failed to create role {Role}: {Errors}",
                        AdminRole,
                        string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                    return;
                }
            }

            // ── Ensure the default admin user exists ──────────────────────────
            var admin = await userManager.FindByNameAsync(AdminUserName);
            if (admin is null)
            {
                admin = new IdentityUser
                {
                    UserName       = AdminUserName,
                    Email          = AdminEmail,
                    EmailConfirmed = true,
                };

                var createResult = await userManager.CreateAsync(admin, AdminPassword);
                if (!createResult.Succeeded)
                {
                    logger.LogError(
                        "Identity seeding: failed to create admin user: {Errors}",
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
                    return;
                }
            }

            // ── Ensure admin user is in the Admin role ────────────────────────
            if (!await userManager.IsInRoleAsync(admin, AdminRole))
                await userManager.AddToRoleAsync(admin, AdminRole);

            logger.LogInformation(
                "Identity seeding completed — admin account '{Username}' is ready.", AdminUserName);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Identity seeding skipped — the database is not yet reachable. " +
                "The admin account will be created on the next successful startup.");
        }
    }
}
