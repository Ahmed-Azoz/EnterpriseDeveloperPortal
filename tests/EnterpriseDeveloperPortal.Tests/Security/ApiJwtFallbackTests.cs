using System.Net;
using System.Net.Http.Headers;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Verifies that the API project starts correctly when <c>Jwt__Secret</c> is absent from
/// configuration (Development-only fallback path), and that tokens issued by
/// <see cref="ITokenService"/> are accepted by the JWT bearer middleware.
///
/// The critical invariant: both <c>JwtService</c> (signing) and <c>AddJwtBearer</c>
/// (validation) must use the same key.  Before the PostConfigure fix they used different
/// keys — <c>JwtService</c> used the class default and the validator used the generated
/// fallback — so every token issued in Development was immediately rejected.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class ApiJwtFallbackTests : IClassFixture<ApiJwtFallbackFactory>
{
    private readonly ApiJwtFallbackFactory _factory;

    public ApiJwtFallbackTests(ApiJwtFallbackFactory factory) => _factory = factory;

    [Fact(DisplayName = "API starts without Jwt:Secret configured (Development fallback is used)")]
    public void Api_WithoutJwtSecretInConfig_StartsSuccessfully()
    {
        // If the factory was created (class fixture instantiated) the host started.
        // This assertion is a guard — if startup threw, the fixture would have blown up
        // before any test ran.
        Assert.NotNull(_factory.Services);
    }

    [Fact(DisplayName = "Token issued by JwtService (fallback secret) is accepted by bearer middleware")]
    public async Task Api_TokenIssuedByJwtService_IsAcceptedByBearerMiddleware()
    {
        // Obtain a token signed with whatever key JwtService resolved at startup.
        using var scope = _factory.Services.CreateScope();
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(Guid.NewGuid(), new[] { "Admin" });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        // GET /api/v1/admin/settings is protected with [Authorize(Policy = "AdminOnly")].
        // With a correctly signed admin token the request must not be rejected by the
        // JWT bearer middleware (401) or the policy (403).  The downstream handler may
        // return any 2xx/5xx code depending on the in-memory DB state — we only care that
        // the authentication + authorization layers accepted the token.
        var response = await client.GetAsync("/api/v1/admin/settings");

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Tampered token (different key) is rejected by bearer middleware (401)")]
    public async Task Api_TamperedToken_IsRejectedByBearerMiddleware()
    {
        // Build a token signed with a key that is intentionally different from the fallback.
        // The middleware must reject it with 401, proving validation is actually enforced.
        using var scope = _factory.Services.CreateScope();

        // Sign with the class-default secret — this is the wrong key when the fallback
        // is active, so it must be rejected.
        var wrongSettings = new EnterpriseDeveloperPortal.Api.Security.JwtSettings
        {
            Secret        = "please-change-this-secret-in-production",
            Issuer        = "EnterprisePortal",
            Audience      = "EnterprisePortalClient",
            ExpiryMinutes = 30
        };
        var wrongService = new EnterpriseDeveloperPortal.Api.Security.JwtService(
            Microsoft.Extensions.Options.Options.Create(wrongSettings));
        var tamperedToken = wrongService.CreateToken(Guid.NewGuid(), new[] { "Admin" });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tamperedToken);

        var response = await client.GetAsync("/api/v1/admin/settings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

/// <summary>
/// <see cref="WebApplicationFactory{TEntryPoint}"/> that exercises the API startup path
/// with no <c>Jwt__Secret</c> environment variable, ensuring the Development fallback
/// code-path in <c>Program.cs</c> is followed.
/// </summary>
public class ApiJwtFallbackFactory : WebApplicationFactory<EnterpriseDeveloperPortal.Api.ApiTestEntryPoint>
{
    private readonly string? _savedSecret;

    public ApiJwtFallbackFactory()
    {
        // Persist the existing value so we can restore it after disposal; other test
        // factories (SecurityTestWebAppFactory) may have written a value already.
        _savedSecret = Environment.GetEnvironmentVariable("Jwt__Secret");

        // Clear the secret so Program.cs takes the Development fallback branch.
        Environment.SetEnvironmentVariable("Jwt__Secret", null);

        // Supply a dummy connection string to satisfy the null-check in AddInfrastructure.
        // The real DbContext is replaced with an in-memory one in ConfigureWebHost.
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection", TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ensure Development environment so the fallback triggers instead of throwing.
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            // Remove the SQL Server DbContext registered by AddInfrastructure so no
            // SQL Server connection is required during tests.
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("ApiJwtFallbackTests"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        // Restore whatever value was present before this factory ran.
        Environment.SetEnvironmentVariable("Jwt__Secret", _savedSecret);
        base.Dispose(disposing);
    }
}
