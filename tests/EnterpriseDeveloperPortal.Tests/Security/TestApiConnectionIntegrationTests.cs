using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Integration tests for <c>POST /Projects/TestApiConnection</c>: admin enforcement,
/// unauthenticated challenge, and SSRF-safe rejection of unsafe target URLs.
/// The outbound "ApiExplorer" named client's primary handler is swapped for a fake
/// handler so no real network call is ever made.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class TestApiConnectionIntegrationTests : IClassFixture<TestApiConnectionTestWebAppFactory>
{
    private readonly TestApiConnectionTestWebAppFactory _factory;

    public TestApiConnectionIntegrationTests(TestApiConnectionTestWebAppFactory factory)
        => _factory = factory;

    [Fact(DisplayName = "Unauthenticated caller receives an authentication challenge")]
    public async Task TestApiConnection_Unauthenticated_ReturnsChallenge()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = "http://api.example.com", TimeoutSeconds = 15 });

        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect or HttpStatusCode.Found,
            $"Expected 401/redirect, got {(int)response.StatusCode}");
    }

    [Fact(DisplayName = "Non-admin authenticated caller receives 403")]
    public async Task TestApiConnection_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = "http://api.example.com", TimeoutSeconds = 15 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Admin with a safe, reachable BaseUrl succeeds")]
    public async Task TestApiConnection_Admin_ValidConfiguration_Succeeds()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = "http://api.example.com", TimeoutSeconds = 15 });

        Assert.True(response.IsSuccessStatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "Missing BaseUrl is rejected safely")]
    public async Task TestApiConnection_MissingBaseUrl_ReturnsSafeFailure()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = (string?)null, TimeoutSeconds = 15 });

        Assert.True(response.IsSuccessStatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("required", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory(DisplayName = "SSRF targets (loopback/private/link-local) are rejected")]
    [InlineData("http://127.0.0.1/orders")]
    [InlineData("http://10.0.0.5/orders")]
    [InlineData("http://169.254.1.1/orders")]
    [InlineData("http://localhost/orders")]
    public async Task TestApiConnection_SsrfTarget_Rejected(string baseUrl)
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = baseUrl, TimeoutSeconds = 15 });

        Assert.True(response.IsSuccessStatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":false", body.Replace(" ", ""));
    }

    [Theory(DisplayName = "Unsupported URL schemes are rejected")]
    [InlineData("ftp://example.com/file")]
    public async Task TestApiConnection_UnsupportedScheme_Rejected(string baseUrl)
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var response = await client.PostAsJsonAsync("/Projects/TestApiConnection", new { BaseUrl = baseUrl, TimeoutSeconds = 15 });

        Assert.True(response.IsSuccessStatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":false", body.Replace(" ", ""));
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<HttpClient> CreateAuthorizedClientAsync(bool isAdmin)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", BuildJwt(isAdmin));

        var xsrf = await GetXsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", xsrf);
        return client;
    }

    private static async Task<string> GetXsrfTokenAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/");
        var html = await resp.Content.ReadAsStringAsync();

        var marker = "name=\"xsrf-token\" content=\"";
        var start = html.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) return string.Empty;
        start += marker.Length;
        var end = html.IndexOf('"', start);
        return end < 0 ? string.Empty : html[start..end];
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
        else
        {
            claims.Add(new Claim("perm", "Read"));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestConstants.JwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "EnterprisePortal",
            audience: "EnterprisePortalClient",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>
/// Fake primary handler for the "ApiExplorer" named client: always returns 200 OK
/// with an empty JSON body so tests never touch the real network.
/// </summary>
public class FakeApiExplorerHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
}

/// <summary>
/// Dedicated <see cref="WebApplicationFactory{TEntryPoint}"/> for TestApiConnection tests,
/// using its own named in-memory database and a fake handler for the outbound "ApiExplorer"
/// named HttpClient so SSRF-safe target URLs resolve without any real network call.
/// </summary>
public class TestApiConnectionTestWebAppFactory : WebApplicationFactory<Program>
{
    public TestApiConnectionTestWebAppFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Secret", TestConstants.JwtSecret);
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // SsrfUrlValidator intentionally relaxes loopback/private/link-local rejection in
        // Development/Test so the local Test API fixture remains reachable. To validate the
        // real Production SSRF policy (the behavior these tests assert on), this host must
        // run under the Production environment name.
        builder.UseEnvironment("Production");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("TestApiConnectionIntegrationTests"));

            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            });

            // Route the "ApiExplorer" named client to a fake handler — no real network calls.
            services.AddHttpClient("ApiExplorer")
                .ConfigurePrimaryHttpMessageHandler(() => new FakeApiExplorerHandler());
        });
    }
}
