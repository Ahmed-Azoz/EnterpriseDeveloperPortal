using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using EnterpriseDeveloperPortal.Infrastructure.Authentication;
using EnterpriseDeveloperPortal.Infrastructure.HealthChecks;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Monitoring;

/// <summary>
/// Covers the System Health feature end to end: per-database health checks, the overall
/// status aggregation, liveness vs. readiness semantics, and the JSON contract consumed
/// by the /Administration/SystemHealth dashboard.
/// </summary>
[Collection(Security.JwtEnvironmentTestCollection.Name)]
public class SystemHealthTests : IClassFixture<SystemHealthTestWebAppFactory>
{
    private readonly SystemHealthTestWebAppFactory _factory;

    public SystemHealthTests(SystemHealthTestWebAppFactory factory) => _factory = factory;

    private HttpClient CreateAdminClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));
        return client;
    }

    [Fact(DisplayName = "GetHealthData returns one entry per registered DbContext (MainDb, IdentityDb)")]
    public async Task GetHealthData_ReturnsEntryPerDatabase()
    {
        var client   = CreateAdminClient();
        var response = await client.GetAsync("/Administration/GetHealthData");
        response.EnsureSuccessStatusCode();

        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var entries = json.RootElement.GetProperty("entries");

        var names = entries.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToList();
        Assert.Contains("MainDb", names);
        Assert.Contains("IdentityDb", names);
    }

    [Fact(DisplayName = "GetHealthData reports Healthy overall and status when all databases connect")]
    public async Task GetHealthData_AllDatabasesHealthy_OverallHealthy()
    {
        var client   = CreateAdminClient();
        var response = await client.GetAsync("/Administration/GetHealthData");
        response.EnsureSuccessStatusCode();

        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", json.RootElement.GetProperty("overall").GetString());

        foreach (var entry in json.RootElement.GetProperty("entries").EnumerateArray())
            Assert.Equal("Healthy", entry.GetProperty("status").GetString());
    }

    [Fact(DisplayName = "GetHealthData exposes a 'checks' count matching the number of entries (fixes 'undefined checks')")]
    public async Task GetHealthData_ChecksCount_MatchesEntryCount()
    {
        var client   = CreateAdminClient();
        var response = await client.GetAsync("/Administration/GetHealthData");
        response.EnsureSuccessStatusCode();

        var json    = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var checks  = json.RootElement.GetProperty("checks").GetInt32();
        var entries = json.RootElement.GetProperty("entries").GetArrayLength();

        Assert.True(checks > 0);
        Assert.Equal(entries, checks);
    }

    [Fact(DisplayName = "GetHealthData never exposes connection strings or credentials")]
    public async Task GetHealthData_DoesNotExposeSecrets()
    {
        var client   = CreateAdminClient();
        var response = await client.GetAsync("/Administration/GetHealthData");
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("User Id", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server=", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "/health/live stays Healthy independent of database checks (liveness never runs DB probes)")]
    public async Task HealthLive_AlwaysHealthy()
    {
        var client   = _factory.CreateClient();
        var response = await client.GetAsync("/health/live");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    [Fact(DisplayName = "/health/ready runs database checks and returns 200 when they are healthy")]
    public async Task HealthReady_RunsDbChecks()
    {
        var client   = _factory.CreateClient();
        var response = await client.GetAsync("/health/ready");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    private static string BuildJwt(bool isAdmin)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        if (isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            claims.Add(new Claim("perm", "Admin"));
        }

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Security.TestConstants.JwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer:             "EnterprisePortal",
            audience:           "EnterprisePortalClient",
            claims:             claims,
            expires:            DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>
/// WebApplicationFactory that replaces both DbContexts with in-memory providers so the
/// System Health tests never require a real SQL Server instance.
/// </summary>
public class SystemHealthTestWebAppFactory : WebApplicationFactory<Program>
{
    public SystemHealthTestWebAppFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Secret", Security.TestConstants.JwtSecret);
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection",
            Security.TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // AddInfrastructure() already added SQL Server's internal EF services to this
            // IServiceCollection for both contexts. Registering UseInMemoryDatabase() on top
            // of that (without an isolated internal service provider) makes EF Core see both
            // providers in the same collection and throw. A single shared in-memory internal
            // provider, dedicated to just these two contexts, avoids that conflict.
            var inMemoryServiceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            ReplaceWithInMemory<ApplicationDbContext>(services, "SystemHealthTests_Main", inMemoryServiceProvider);
            ReplaceWithInMemory<AuthenticationDbContext>(services, "SystemHealthTests_Identity", inMemoryServiceProvider);

            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
    }

    private static void ReplaceWithInMemory<TContext>(
        IServiceCollection services, string dbName, IServiceProvider internalServiceProvider)
        where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<TContext>();

        services.AddDbContext<TContext>(options =>
            options.UseInMemoryDatabase(dbName).UseInternalServiceProvider(internalServiceProvider));
    }
}

/// <summary>
/// Unit tests for <see cref="DbContextConnectivityHealthCheck{TContext}"/> in isolation,
/// independent of the ASP.NET Core host, covering the healthy/unhealthy/timeout matrix.
/// </summary>
public class DbContextConnectivityHealthCheckTests
{
    [Fact(DisplayName = "Reachable (in-memory) database reports Healthy")]
    public async Task ReachableDatabase_ReportsHealthy()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("HealthCheckUnitTest_Healthy")
            .Options;
        using var context = new ApplicationDbContext(options);

        var check  = new DbContextConnectivityHealthCheck<ApplicationDbContext>(context, TimeSpan.FromSeconds(5));
        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact(DisplayName = "Unreachable database reports Unhealthy without hanging past the configured timeout")]
    public async Task UnreachableDatabase_ReportsUnhealthy_WithinTimeout()
    {
        // Non-routable test address (RFC 5737 TEST-NET-1) with a tight connect timeout so the
        // underlying driver fails fast; the health check's own bound is the safety net.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=192.0.2.1;Database=unreachable;Connect Timeout=1;TrustServerCertificate=True")
            .Options;
        using var context = new ApplicationDbContext(options);

        var timeout = TimeSpan.FromSeconds(3);
        var check   = new DbContextConnectivityHealthCheck<ApplicationDbContext>(context, timeout);

        var sw     = System.Diagnostics.Stopwatch.StartNew();
        var result = await check.CheckHealthAsync(new HealthCheckContext());
        sw.Stop();

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        // Generous upper bound to allow for CI scheduling jitter while still proving the
        // check does not hang indefinitely on an unreachable server.
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(15),
            $"Health check took {sw.Elapsed}, expected it to fail fast and never hang.");
        Assert.DoesNotContain("Server=", result.Description ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
