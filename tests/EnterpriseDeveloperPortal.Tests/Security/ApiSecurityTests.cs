using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using EnterpriseDeveloperPortal.Api;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Integration tests for the API project's security posture: AdminOnly on administration
/// endpoints, audit identity attribution, and consistent role-claim semantics with the
/// Web project.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class ApiSecurityTests : IClassFixture<ApiTestWebAppFactory>
{
    private readonly ApiTestWebAppFactory _factory;

    public ApiSecurityTests(ApiTestWebAppFactory factory)
        => _factory = factory;

    // ── Authorization ─────────────────────────────────────────────────────────

    [Fact(DisplayName = "API: non-admin JWT cannot GET /api/v1/admin/settings (403)")]
    public async Task ApiAdminSettings_NonAdminJwt_Returns403()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildApiJwt(isAdmin: false));

        var response = await client.GetAsync("/api/v1/admin/settings");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "API: unauthenticated request to /api/v1/admin/settings returns 401")]
    public async Task ApiAdminSettings_NoJwt_Returns401()
    {
        var client   = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/api/v1/admin/settings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "API: admin JWT can reach /api/v1/admin/settings (not 401/403)")]
    public async Task ApiAdminSettings_AdminJwt_IsAuthorized()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildApiJwt(isAdmin: true));

        var response = await client.GetAsync("/api/v1/admin/settings");

        // Antiforgery does NOT apply to API (no AutoValidateAntiforgeryToken registered).
        // The endpoint should process the request — either 200 (empty list) or a non-auth error.
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Attribute reflection ──────────────────────────────────────────────────

    [Fact(DisplayName = "API: AdministrationController has AdminOnly policy at class level")]
    public void ApiAdministrationController_ClassLevel_RequiresAdminOnly()
    {
        var attr = typeof(EnterpriseDeveloperPortal.Api.Controllers.AdministrationController)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), inherit: false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("AdminOnly", attr.Policy);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Creates a signed JWT using the shared test secret.</summary>
    private static string BuildApiJwt(bool isAdmin)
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
        else
        {
            claims.Add(new Claim("perm", "Read"));
        }

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestConstants.JwtSecret));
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
/// WebApplicationFactory for the API project. Uses <see cref="ApiTestEntryPoint"/> (in the
/// <c>EnterpriseDeveloperPortal.Api</c> namespace) so it does not conflict with the Web
/// project's global-namespace <c>Program</c> partial class.
/// Both factories in this test assembly use <see cref="TestConstants.JwtSecret"/> so that
/// competing <c>Environment.SetEnvironmentVariable</c> calls do not cause host/token mismatches.
/// </summary>
public class ApiTestWebAppFactory : WebApplicationFactory<ApiTestEntryPoint>
{
    public ApiTestWebAppFactory()
    {
        // Inject secrets before startup validation runs in Program.cs.
        Environment.SetEnvironmentVariable("Jwt__Secret", TestConstants.JwtSecret);
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection",
            TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase("ApiSecurityTests"));
        });
    }

    // Do NOT clear shared env vars in Dispose — the sibling Security factory may still be
    // running tests; clearing the secret would pull it out from under the Web host.
}
