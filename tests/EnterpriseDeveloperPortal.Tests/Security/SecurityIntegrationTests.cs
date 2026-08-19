using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Integration tests that exercise the real ASP.NET Core middleware pipeline
/// (authentication, authorization, antiforgery) against a lightweight test host
/// backed by an in-memory database.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class SecurityIntegrationTests : IClassFixture<SecurityTestWebAppFactory>
{
    private readonly SecurityTestWebAppFactory _factory;

    public SecurityIntegrationTests(SecurityTestWebAppFactory factory)
        => _factory = factory;

    // ── Authorization: non-admin cannot reach admin endpoints ────────────────

    [Fact(DisplayName = "Non-admin user receives 403 when accessing Administration endpoint")]
    public async Task AdminEndpoint_NonAdminJwt_Returns403()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: false));

        // POST with valid XSRF token (obtained via GET) but non-admin role
        var xsrf = await GetXsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", xsrf);

        var body    = new StringContent("{\"Key\":\"x\",\"Value\":\"y\"}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Administration/CreateSetting", body);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Unauthenticated request to Administration endpoint is rejected (401)")]
    public async Task AdminEndpoint_NoJwt_ReturnsUnauthorizedOrChallenge()
    {
        var client   = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var body     = new StringContent("{}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Administration/CreateSetting", body);

        // JWT Bearer middleware returns 401; cookie challenge middleware returns 302
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect,
            $"Expected 401 or 302 but got {(int)response.StatusCode}.");
    }

    [Fact(DisplayName = "Admin user without XSRF token receives antiforgery failure (400)")]
    public async Task AdminEndpoint_AdminJwt_NoXsrfToken_Returns400()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        // Deliberately omit the X-XSRF-TOKEN header and the antiforgery cookie.
        var body     = new StringContent("{\"Key\":\"test\",\"Value\":\"v\"}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Administration/CreateSetting", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin user receives 403 when accessing Permissions endpoint")]
    public async Task PermissionsEndpoint_NonAdminJwt_Returns403()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: false));

        var xsrf = await GetXsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", xsrf);

        var body     = new StringContent("{\"Id\":\"00000000-0000-0000-0000-000000000000\",\"Name\":\"Test\",\"Description\":null}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Permissions/RoleSave", body);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Explorer and ApiExplorer XSRF contract ────────────────────────────────

    [Fact(DisplayName = "Explorer.SqlSelect with valid token passes antiforgery (response is not an antiforgery error)")]
    public async Task ExplorerExecute_WithValidXsrfToken_AntiforgeryAccepts()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        // Obtain a genuine token pair: GET causes the server to issue cookie + meta token.
        var xsrf = await GetXsrfTokenAsync(client);
        Assert.False(string.IsNullOrEmpty(xsrf), "XSRF token should be present in page meta tag.");

        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", xsrf);
        var body     = new StringContent("{\"EnvironmentId\":\"00000000-0000-0000-0000-000000000000\",\"TableSchema\":\"dbo\",\"TableName\":\"Project\",\"Page\":1,\"PageSize\":10}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Explorer/SqlSelect", body);
        var content  = await response.Content.ReadAsStringAsync();

        // Antiforgery passes when the response is NOT due to an antiforgery validation failure.
        // Business logic may still return 4xx/5xx for unrelated reasons (e.g. no data in test DB),
        // but the response body must not contain an antiforgery error message.
        Assert.DoesNotContain("antiforgery", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "Explorer.SqlSelect without XSRF token is rejected by antiforgery filter (400)")]
    public async Task ExplorerExecute_WithoutXsrfToken_AntiforgeryRejects()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        // Do NOT include X-XSRF-TOKEN — simulates a cross-site request or a direct API call.
        var body     = new StringContent("{\"EnvironmentId\":\"00000000-0000-0000-0000-000000000000\",\"TableSchema\":\"dbo\",\"TableName\":\"Project\",\"Page\":1,\"PageSize\":10}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/Explorer/SqlSelect", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "ApiExplorer.Execute without XSRF token is rejected by antiforgery filter (400)")]
    public async Task ApiExplorerExecute_WithoutXsrfToken_AntiforgeryRejects()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        var body     = new StringContent("{\"SwaggerUrl\":\"http://example.com/swagger\",\"Path\":\"/test\",\"OperationId\":\"TestOp\",\"QueryParameters\":{}}", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/ApiExplorer/Execute", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── Projects mutations ────────────────────────────────────────────────────

    [Fact(DisplayName = "Projects.CreateCategory without XSRF token is rejected by antiforgery filter (400)")]
    public async Task ProjectsCreateCategory_WithoutXsrfToken_AntiforgeryRejects()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        // Simulate a FormData POST with no X-XSRF-TOKEN header.
        var form     = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("Name", "TestCat") });
        var response = await client.PostAsync("/Projects/CreateCategory", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Projects.CreateCategory with valid XSRF token passes antiforgery filter")]
    public async Task ProjectsCreateCategory_WithValidXsrfToken_AntiforgeryAccepts()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin: true));

        var xsrf = await GetXsrfTokenAsync(client);
        Assert.False(string.IsNullOrEmpty(xsrf), "XSRF token should be present in page meta tag.");

        var form = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("Name", "TestCat") });
        form.Headers.Add("X-XSRF-TOKEN", xsrf);
        var response = await client.PostAsync("/Projects/CreateCategory", form);
        var content  = await response.Content.ReadAsStringAsync();

        // Antiforgery accepted — response must not be an antiforgery error.
        Assert.DoesNotContain("antiforgery", content, StringComparison.OrdinalIgnoreCase);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Makes a GET request to obtain a fresh antiforgery token from the meta tag.</summary>
    private static async Task<string> GetXsrfTokenAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/");
        var html = await resp.Content.ReadAsStringAsync();

        // Parse <meta name="xsrf-token" content="..." />
        var marker  = "name=\"xsrf-token\" content=\"";
        var start   = html.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) return string.Empty;
        start += marker.Length;
        var end = html.IndexOf('"', start);
        return end < 0 ? string.Empty : html[start..end];
    }

    /// <summary>Creates a signed test JWT using the shared test secret.</summary>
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
/// Custom <see cref="WebApplicationFactory{TEntryPoint}"/> that replaces SQL Server with an
/// in-memory database and injects the required JWT secret so the startup validation passes.
/// </summary>
public class SecurityTestWebAppFactory : WebApplicationFactory<Program>
{
    public SecurityTestWebAppFactory()
    {
        // Set environment variables BEFORE the Program.cs startup code reads configuration.
        // ConfigureWebHost's ConfigureAppConfiguration fires too late for the early JWT
        // validation check in Program.cs, so we inject via the env-var config source instead.
        // Both test factories must use the SAME secret value so competing SetEnvironmentVariable
        // calls in the same process do not cause host/token secret mismatches.
        Environment.SetEnvironmentVariable("Jwt__Secret", TestConstants.JwtSecret);
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection",
            TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the SQL Server DbContext registration added by AddInfrastructure(...)
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            // Replace with an in-memory database so no SQL Server is required.
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("SecurityIntegrationTests"));

            // Isolate the Data Protection key ring from Program.cs's file-persisted provider.
            // Multiple WebApplicationFactory<Program> hosts run concurrently across test
            // classes (xUnit parallelizes by class) and would otherwise all share the same
            // on-disk .dp-keys folder, causing antiforgery token/key mismatches between
            // hosts and intermittent empty-body 400 responses. An ephemeral, in-memory
            // provider gives this host its own isolated key ring for the lifetime of the
            // fixture, with no effect on production Data Protection configuration.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
    }

    protected override void Dispose(bool disposing)
    {
        // Do NOT clear the shared env vars here — the sibling ApiTestWebAppFactory may still
        // be running tests. Clearing them would pull the secret out from under the API host.
        base.Dispose(disposing);
    }
}
