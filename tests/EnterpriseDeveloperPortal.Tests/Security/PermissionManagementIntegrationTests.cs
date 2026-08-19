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
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Integration tests for the Permission Management endpoints added to
/// <c>PermissionsController</c>: permission CRUD, role-permission assignment, and
/// direct user-permission assignment. Verifies AdminOnly enforcement and the
/// happy-path CQRS flow against an in-memory database.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class PermissionManagementIntegrationTests : IClassFixture<PermissionManagementTestWebAppFactory>
{
    private readonly PermissionManagementTestWebAppFactory _factory;

    public PermissionManagementIntegrationTests(PermissionManagementTestWebAppFactory factory)
        => _factory = factory;

    // ── AdminOnly enforcement ────────────────────────────────────────────────

    [Fact(DisplayName = "Non-admin cannot create a permission")]
    public async Task PermissionSave_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = (Guid?)null,
            ResourceType = "Table",
            ResourceIdentifier = "dbo.Customers",
            Action = "SELECT",
            Description = "test"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot assign a permission to a role")]
    public async Task AssignPermissionToRole_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new
        {
            RoleId = Guid.NewGuid(),
            PermissionId = Guid.NewGuid()
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot assign a permission directly to a user")]
    public async Task AssignPermissionToUser_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.PostAsJsonAsync("/Permissions/AssignPermissionToUser", new
        {
            SubjectUserId = Guid.NewGuid(),
            PermissionId = Guid.NewGuid()
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Admin happy path ─────────────────────────────────────────────────────

    [Fact(DisplayName = "Admin can create a permission")]
    public async Task PermissionSave_Admin_CreatesPermission()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = (Guid?)null,
            ResourceType = "Table",
            ResourceIdentifier = "dbo.Customers",
            Action = "SELECT",
            Description = "Allow select on customers"
        });

        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Expected success, got {(int)response.StatusCode}: {content}");
    }

    [Fact(DisplayName = "Invalid permission (missing required fields) is rejected")]
    public async Task PermissionSave_Admin_InvalidResource_Returns400()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = (Guid?)null,
            ResourceType = "",
            ResourceIdentifier = "",
            Action = "",
            Description = (string?)null
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Admin can assign a permission to a role, and duplicate assignment is idempotent")]
    public async Task AssignPermissionToRole_Admin_AssignsAndIsIdempotent()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var projectId = await EnsureTestProjectAsync();
        var roleId = await CreateRoleAsync(client, "PermTestRole-" + Guid.NewGuid());
        // The role is project-scoped, so its permission must belong to the same project
        // (AssignPermissionToRoleCommandHandler rejects cross-project assignment).
        var permissionId = await CreatePermissionAsync(client, "Table", "dbo.Orders", "SELECT", projectId);

        var first = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(first.IsSuccessStatusCode);

        // Duplicate assignment must be handled safely (idempotent success), not an error.
        var second = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(second.IsSuccessStatusCode);

        var ids = await client.GetFromJsonAsync<List<Guid>>("/Permissions/RolePermissionIds?roleId=" + roleId);
        Assert.NotNull(ids);
        Assert.Single(ids!.Where(x => x == permissionId));
    }

    [Fact(DisplayName = "Admin can remove a permission from a role")]
    public async Task RemovePermissionFromRole_Admin_RemovesAssignment()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var projectId = await EnsureTestProjectAsync();
        var roleId = await CreateRoleAsync(client, "PermTestRole-" + Guid.NewGuid());
        var permissionId = await CreatePermissionAsync(client, "Table", "dbo.Products", "UPDATE", projectId);

        var assignResponse = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(assignResponse.IsSuccessStatusCode, await assignResponse.Content.ReadAsStringAsync());
        var removeResponse = await client.PostAsJsonAsync("/Permissions/RemovePermissionFromRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(removeResponse.IsSuccessStatusCode);

        var ids = await client.GetFromJsonAsync<List<Guid>>("/Permissions/RolePermissionIds?roleId=" + roleId);
        Assert.NotNull(ids);
        Assert.DoesNotContain(permissionId, ids!);
    }

    [Fact(DisplayName = "Admin cannot assign a permission to a non-existent role")]
    public async Task AssignPermissionToRole_Admin_NonExistentRole_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var permissionId = await CreatePermissionAsync(client, "Table", "dbo.OrderItems", "SELECT");

        var response = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = Guid.NewGuid(), PermissionId = permissionId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Admin cannot assign a non-existent permission to a role")]
    public async Task AssignPermissionToRole_Admin_NonExistentPermission_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var roleId = await CreateRoleAsync(client, "PermTestRole-" + Guid.NewGuid());

        var response = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Admin cannot assign a permission to a non-existent user")]
    public async Task AssignPermissionToUser_Admin_NonExistentUser_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var permissionId = await CreatePermissionAsync(client, "Table", "vw_OrderSummary", "SELECT");

        var response = await client.PostAsJsonAsync("/Permissions/AssignPermissionToUser", new { SubjectUserId = Guid.NewGuid(), PermissionId = permissionId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<Guid> CreateRoleAsync(HttpClient client, string name)
    {
        // Priority 9: every new role must belong to a project, so seed one for this test.
        var projectId = await EnsureTestProjectAsync();

        var response = await client.PostAsJsonAsync("/Permissions/RoleSave", new { Id = Guid.Empty, ProjectId = projectId, Name = name, Description = (string?)null });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        // RoleSave does not return the created ID, so look it up via Roles().
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = db.Roles.OrderByDescending(r => r.Id).FirstOrDefault(r => r.Name == name);
        Assert.NotNull(role);
        return role!.Id;
    }

    private Guid? _testProjectId;

    /// <summary>
    /// Seeds (once per test-run) a Category + Project directly in the in-memory database so
    /// role-creation tests can supply a real, required ProjectId without duplicating the full
    /// Projects creation flow.
    /// </summary>
    private async Task<Guid> EnsureTestProjectAsync()
    {
        if (_testProjectId.HasValue)
            return _testProjectId.Value;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var category = new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category
        {
            Id = Guid.NewGuid(),
            Name = "PermTestCategory-" + Guid.NewGuid()
        };
        db.Categories.Add(category);

        var project = new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Project
        {
            Id = Guid.NewGuid(),
            Name = "PermTestProject-" + Guid.NewGuid(),
            CategoryId = category.Id
        };
        db.Projects.Add(project);

        await db.SaveChangesAsync();

        _testProjectId = project.Id;
        return project.Id;
    }

    private async Task<Guid> CreatePermissionAsync(HttpClient client, string resourceType, string resourceIdentifier, string action, Guid? projectId = null)
    {
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = projectId,
            ResourceType = resourceType,
            ResourceIdentifier = resourceIdentifier,
            Action = action,
            Description = (string?)null
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var permission = db.Permissions
            .OrderByDescending(p => p.Id)
            .FirstOrDefault(p => p.ResourceType == resourceType && p.ResourceIdentifier == resourceIdentifier && p.Action == action);
        Assert.NotNull(permission);
        return permission!.Id;
    }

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
/// Dedicated <see cref="WebApplicationFactory{TEntryPoint}"/> for permission-management tests,
/// using its own named in-memory database so it does not interfere with
/// <c>SecurityIntegrationTests</c>' shared database.
/// </summary>
public class PermissionManagementTestWebAppFactory : WebApplicationFactory<Program>
{
    public PermissionManagementTestWebAppFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Secret", TestConstants.JwtSecret);
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", TestConstants.ConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("PermissionManagementIntegrationTests"));

            // Isolate the Data Protection key ring from Program.cs's file-persisted provider.
            // Multiple WebApplicationFactory<Program> hosts run concurrently across test
            // classes (xUnit parallelizes by class) and would otherwise all share the same
            // on-disk .dp-keys folder, causing antiforgery token/key mismatches between
            // hosts and intermittent empty-body 400 responses. An ephemeral, in-memory
            // provider gives this host its own isolated key ring for the lifetime of the
            // fixture, with no effect on production Data Protection configuration.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            // TEST-ONLY: make JWT Bearer the default authenticate scheme for this host so
            // that GET / (used by GetXsrfTokenAsync to mint the antiforgery token/cookie
            // pair) resolves the same claims-based user as POST /Permissions/PermissionSave
            // (which explicitly opts into JWT Bearer). Without this, GET / falls back to the
            // app's default Cookie scheme and resolves an anonymous user, so the antiforgery
            // token is minted for a different claims-based identity than the one validated
            // on POST, causing AntiforgeryValidationException. This has no effect on
            // production behavior, which is configured entirely in Program.cs.
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            });
        });
    }
}
