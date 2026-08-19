using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using EnterpriseDeveloperPortal.Infrastructure.Authentication;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Integration tests (Priority 9.8) for the Priority 9.2-9.6 endpoints added to
/// <c>PermissionsController</c>: <c>GetRolesForProject</c>, <c>GetPermissionsGrid</c>,
/// <c>GetUserRoleAssignments</c>, <c>AssignUserRole</c>, and <c>RemoveUserRole</c>.
/// Verifies AdminOnly enforcement, project-scoping, Direct-vs-Role grid behavior, and
/// duplicate/cross-project rejection, against a dedicated in-memory database so this
/// class does not interfere with other permission-related test classes.
/// </summary>
[Collection(JwtEnvironmentTestCollection.Name)]
public class UserRoleAndGridEndpointsTests : IClassFixture<UserRoleAndGridTestWebAppFactory>
{
    private readonly UserRoleAndGridTestWebAppFactory _factory;

    public UserRoleAndGridEndpointsTests(UserRoleAndGridTestWebAppFactory factory)
        => _factory = factory;

    // ── Unauthenticated browser redirect (Priority 9.7) ────────────────
    // Browser page GETs (no Authorization header, Accept: text/html) must be redirected to
    // /Account/Login instead of receiving a bare 401 — see
    // BrowserRedirectAuthorizationMiddlewareResultHandler for the root-cause rationale.

    [Fact(DisplayName = "Unauthenticated browser GET /Permissions redirects to Login")]
    public async Task Permissions_Index_Unauthenticated_RedirectsToLogin()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html");

        var response = await client.GetAsync("/Permissions");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact(DisplayName = "Unauthenticated browser GET /Projects redirects to Login")]
    public async Task Projects_Index_Unauthenticated_RedirectsToLogin()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html");

        var response = await client.GetAsync("/Projects");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact(DisplayName = "Unauthenticated Ajax GET /Permissions/GetPermissionsGrid still returns 401 (API behavior preserved)")]
    public async Task PermissionsGrid_Unauthenticated_Ajax_Returns401()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

        var response = await client.GetAsync("/Permissions/GetPermissionsGrid");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "Authenticated non-admin GET /Permissions returns 403 (not redirected)")]
    public async Task Permissions_Index_AuthenticatedNonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html");

        var response = await client.GetAsync("/Permissions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Non-admin rejection ─────────────────────────────────────────────

    [Fact(DisplayName = "Non-admin cannot call GetRolesForProject")]
    public async Task GetRolesForProject_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.GetAsync("/Permissions/GetRolesForProject?projectId=" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot call GetPermissionsGrid")]
    public async Task GetPermissionsGrid_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.GetAsync("/Permissions/GetPermissionsGrid");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot call GetUserRoleAssignments")]
    public async Task GetUserRoleAssignments_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.GetAsync("/Permissions/GetUserRoleAssignments");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot call AssignUserRole")]
    public async Task AssignUserRole_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = Guid.NewGuid(), RoleId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact(DisplayName = "Non-admin cannot call RemoveUserRole")]
    public async Task RemoveUserRole_NonAdmin_Returns403()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: false);
        var response = await client.PostAsJsonAsync("/Permissions/RemoveUserRole", new { UserId = Guid.NewGuid(), RoleId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── GetRolesForProject ───────────────────────────────────────────────

    [Fact(DisplayName = "Admin: GetRolesForProject returns only roles for the requested project")]
    public async Task GetRolesForProject_Admin_ReturnsOnlyRolesForProject()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var projectA = await CreateProjectAsync();
        var projectB = await CreateProjectAsync();
        var roleA = await CreateRoleAsync(client, "RFP-RoleA-" + Guid.NewGuid(), projectA);
        var roleB = await CreateRoleAsync(client, "RFP-RoleB-" + Guid.NewGuid(), projectB);

        var response = await client.GetAsync("/Permissions/GetRolesForProject?projectId=" + projectA);
        Assert.True(response.IsSuccessStatusCode);

        var roles = await response.Content.ReadFromJsonAsync<List<RoleLite>>();
        Assert.NotNull(roles);
        Assert.Contains(roles!, r => r.Id == roleA);
        Assert.DoesNotContain(roles!, r => r.Id == roleB);
    }

    [Fact(DisplayName = "Admin: GetRolesForProject with non-existent project returns empty list, not an error")]
    public async Task GetRolesForProject_Admin_NonExistentProject_ReturnsEmpty()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.GetAsync("/Permissions/GetRolesForProject?projectId=" + Guid.NewGuid());
        Assert.True(response.IsSuccessStatusCode);

        var roles = await response.Content.ReadFromJsonAsync<List<RoleLite>>();
        Assert.NotNull(roles);
        Assert.Empty(roles!);
    }

    [Fact(DisplayName = "Admin: GetRolesForProject with default/empty projectId returns BadRequest")]
    public async Task GetRolesForProject_Admin_EmptyProjectId_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.GetAsync("/Permissions/GetRolesForProject?projectId=" + Guid.Empty);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── GetPermissionsGrid ───────────────────────────────────────────────

    [Fact(DisplayName = "Admin: GetPermissionsGrid shows Role = 'Direct' for direct user permissions")]
    public async Task GetPermissionsGrid_Admin_DirectPermission_ShowsRoleDirect()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var userId = await CreateUserAsync();
        var projectId = await CreateProjectAsync();
        var permissionId = await CreateDirectPermissionAsync(client, userId, projectId, "dbo.GridDirect_" + Guid.NewGuid(), "SELECT");

        var rows = await client.GetFromJsonAsync<List<GridRow>>("/Permissions/GetPermissionsGrid");
        Assert.NotNull(rows);

        var row = rows!.Single(r => r.Id == permissionId);
        Assert.Equal("Direct", row.RoleName);
        Assert.Equal(userId, row.UserId);
        Assert.Equal(projectId, row.ProjectId);
        Assert.Equal("SELECT", row.Action);
        Assert.Equal(1, row.Effect); // Allow
    }

    [Fact(DisplayName = "Admin: GetPermissionsGrid shows actual Role name for role-based permissions")]
    public async Task GetPermissionsGrid_Admin_RolePermission_ShowsActualRoleName()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var userId = await CreateUserAsync();
        var projectId = await CreateProjectAsync();
        var roleName = "GridRole-" + Guid.NewGuid();
        var roleId = await CreateRoleAsync(client, roleName, projectId);
        var permissionId = await CreatePermissionAsync(client, "Table", "dbo.GridRoleTable_" + Guid.NewGuid(), "UPDATE", projectId, description: "grid role perm");

        var assign = await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(assign.IsSuccessStatusCode, await assign.Content.ReadAsStringAsync());

        var assignUser = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleId });
        Assert.True(assignUser.IsSuccessStatusCode, await assignUser.Content.ReadAsStringAsync());

        var rows = await client.GetFromJsonAsync<List<GridRow>>("/Permissions/GetPermissionsGrid");
        Assert.NotNull(rows);

        var row = rows!.Single(r => r.Id == permissionId && r.UserId == userId);
        Assert.Equal(roleName, row.RoleName);
        Assert.Equal(projectId, row.ProjectId);
        Assert.Equal("UPDATE", row.Action);
        Assert.Equal("grid role perm", row.Description);
    }

    // ── GetUserRoleAssignments ───────────────────────────────────────────

    [Fact(DisplayName = "Admin: GetUserRoleAssignments does not expose assignments from unrelated projects incorrectly")]
    public async Task GetUserRoleAssignments_Admin_ScopesProjectPerAssignment()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);

        var projectA = await CreateProjectAsync();
        var projectB = await CreateProjectAsync();
        var roleA = await CreateRoleAsync(client, "URA-RoleA-" + Guid.NewGuid(), projectA);
        var roleB = await CreateRoleAsync(client, "URA-RoleB-" + Guid.NewGuid(), projectB);

        var userA = await CreateUserAsync();
        var userB = await CreateUserAsync();

        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userA, RoleId = roleA })).IsSuccessStatusCode);
        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userB, RoleId = roleB })).IsSuccessStatusCode);

        var assignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.NotNull(assignments);

        var rowA = assignments!.Single(a => a.UserId == userA && a.RoleId == roleA);
        Assert.Equal(projectA, rowA.ProjectId);

        var rowB = assignments!.Single(a => a.UserId == userB && a.RoleId == roleB);
        Assert.Equal(projectB, rowB.ProjectId);

        // The two projects must not be conflated.
        Assert.NotEqual(rowA.ProjectId, rowB.ProjectId);
    }

    // ── AssignUserRole ───────────────────────────────────────────────────

    [Fact(DisplayName = "Admin can assign a valid User + Project + Role combination")]
    public async Task AssignUserRole_Admin_ValidCombination_Succeeds()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var projectId = await CreateProjectAsync();
        var roleId = await CreateRoleAsync(client, "Assign-Role-" + Guid.NewGuid(), projectId);
        var userId = await CreateUserAsync();

        var response = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleId });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        var assignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.Contains(assignments!, a => a.UserId == userId && a.RoleId == roleId && a.ProjectId == projectId);
    }

    [Fact(DisplayName = "Duplicate User + Project + Role assignment is idempotent, not an error")]
    public async Task AssignUserRole_Admin_Duplicate_IsIdempotent()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var projectId = await CreateProjectAsync();
        var roleId = await CreateRoleAsync(client, "Dup-Role-" + Guid.NewGuid(), projectId);
        var userId = await CreateUserAsync();

        var first = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleId });
        Assert.True(first.IsSuccessStatusCode);

        var second = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleId });
        Assert.True(second.IsSuccessStatusCode);

        var assignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.Single(assignments!.Where(a => a.UserId == userId && a.RoleId == roleId));
    }

    [Fact(DisplayName = "AssignUserRole rejects a non-existent Role")]
    public async Task AssignUserRole_Admin_NonExistentRole_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = Guid.NewGuid(), RoleId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "AssignUserRole rejects missing UserId/RoleId")]
    public async Task AssignUserRole_Admin_EmptyIds_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var response = await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = Guid.Empty, RoleId = Guid.Empty });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "A user can hold different roles for different projects without cross-project bleed")]
    public async Task AssignUserRole_Admin_SameUserDifferentProjects_KeepsRolesScoped()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var projectA = await CreateProjectAsync();
        var projectB = await CreateProjectAsync();
        var roleA = await CreateRoleAsync(client, "Scoped-RoleA-" + Guid.NewGuid(), projectA);
        var roleB = await CreateRoleAsync(client, "Scoped-RoleB-" + Guid.NewGuid(), projectB);
        var userId = await CreateUserAsync();

        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleA })).IsSuccessStatusCode);
        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleB })).IsSuccessStatusCode);

        var assignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        var forUser = assignments!.Where(a => a.UserId == userId).ToList();

        Assert.Equal(2, forUser.Count);
        Assert.Contains(forUser, a => a.RoleId == roleA && a.ProjectId == projectA);
        Assert.Contains(forUser, a => a.RoleId == roleB && a.ProjectId == projectB);
    }

    // ── RemoveUserRole ───────────────────────────────────────────────────

    [Fact(DisplayName = "Admin can remove an existing user-role assignment")]
    public async Task RemoveUserRole_Admin_RemovesAssignment()
    {
        var client = await CreateAuthorizedClientAsync(isAdmin: true);
        var projectId = await CreateProjectAsync();
        var roleId = await CreateRoleAsync(client, "Remove-Role-" + Guid.NewGuid(), projectId);
        var userId = await CreateUserAsync();

        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignUserRole", new { UserId = userId, RoleId = roleId })).IsSuccessStatusCode);

        // Point 1: assignment exists before removal.
        var beforeAssignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.Contains(beforeAssignments!, a => a.UserId == userId && a.RoleId == roleId);

        var remove = await client.PostAsJsonAsync("/Permissions/RemoveUserRole", new { UserId = userId, RoleId = roleId });
        // Point 2: remove operation succeeds.
        Assert.True(remove.IsSuccessStatusCode, await remove.Content.ReadAsStringAsync());

        // Point 3: the assignment is soft-deleted (row still present with IsDeleted = true),
        // not hard-deleted — verified by querying the DbContext without the query filter.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var raw = await db.UserRoles
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
            Assert.NotNull(raw);
            Assert.True(raw!.IsDeleted, "Expected the UserRole row to be soft-deleted (IsDeleted = true), not left active or hard-deleted.");
        }

        // Point 4: GetUserRoleAssignments no longer returns the removed assignment.
        var assignments = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.DoesNotContain(assignments!, a => a.UserId == userId && a.RoleId == roleId);

        // Point 5: the assignment does not reappear after a subsequent "refresh" (repeat GET).
        var assignmentsAfterRefresh = await client.GetFromJsonAsync<List<AssignmentRow>>("/Permissions/GetUserRoleAssignments");
        Assert.DoesNotContain(assignmentsAfterRefresh!, a => a.UserId == userId && a.RoleId == roleId);

        // Point 6: the user no longer receives the role-based permission through the removed
        // assignment — the permissions grid must not attribute any row to this user via this role.
        var permissionId = await CreatePermissionAsync(client, "Table", "[dbo].[RemoveUserRoleTest]", "SELECT", projectId);
        Assert.True((await client.PostAsJsonAsync("/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId })).IsSuccessStatusCode);
        var grid = await client.GetFromJsonAsync<List<GridRow>>("/Permissions/GetPermissionsGrid");
        Assert.DoesNotContain(grid!, r => r.UserId == userId && r.RoleId == roleId);
    }

    // ── Types ────────────────────────────────────────────────────────────

    private sealed record RoleLite(Guid Id, string Name);
    private sealed record GridRow(
        Guid Id,
        string Kind,
        Guid? UserId,
        string? UserName,
        Guid? ProjectId,
        string? ProjectName,
        Guid? RoleId,
        string RoleName,
        string ResourceType,
        string ResourceIdentifier,
        string Action,
        int Effect,
        string? Description,
        DateTime CreatedAt);
    private sealed record AssignmentRow(Guid Id, Guid UserId, string? UserName, Guid RoleId, string RoleName, Guid? ProjectId, string? ProjectName);

    // ── Helpers ──────────────────────────────────────────────────────────

    private async Task<Guid> CreateRoleAsync(HttpClient client, string name, Guid projectId)
    {
        var response = await client.PostAsJsonAsync("/Permissions/RoleSave", new { Id = Guid.Empty, ProjectId = projectId, Name = name, Description = (string?)null });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = db.Roles.OrderByDescending(r => r.Id).FirstOrDefault(r => r.Name == name);
        Assert.NotNull(role);
        return role!.Id;
    }

    private async Task<Guid> CreatePermissionAsync(HttpClient client, string resourceType, string resourceIdentifier, string action, Guid? projectId = null, string? description = null)
    {
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = projectId,
            ResourceType = resourceType,
            ResourceIdentifier = resourceIdentifier,
            Action = action,
            Description = description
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

    private async Task<Guid> CreateDirectPermissionAsync(HttpClient client, Guid subjectUserId, Guid projectId, string resourceIdentifier, string action)
    {
        // Server-side validation requires the table to actually belong to the project
        // (defends against a manipulated request), so seed a matching Resource row first.
        await SeedTableResourceAsync(projectId, resourceIdentifier);

        // PermissionSave creates a direct grant in one step when SubjectUserId is supplied.
        var response = await client.PostAsJsonAsync("/Permissions/PermissionSave", new
        {
            Id = Guid.Empty,
            ProjectId = projectId,
            ResourceType = "Table",
            ResourceIdentifier = resourceIdentifier,
            Action = action,
            Description = (string?)null,
            SubjectUserId = subjectUserId
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var permission = db.Permissions
            .OrderByDescending(p => p.Id)
            .First(p => p.ResourceIdentifier == resourceIdentifier && p.Action == action);
        return permission.Id;
    }

    private async Task SeedTableResourceAsync(Guid projectId, string resourceName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var exists = db.Resources.Any(r => r.ProjectId == projectId && r.ResourceName == resourceName);
        if (exists) return;

        db.Resources.Add(new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ResourceRecord
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            ResourceType = (int)EnterpriseDeveloperPortal.Domain.Entities.ResourceType.Table,
            ResourceName = resourceName,
            IsActive = true,
            Source = "Database"
        });
        await db.SaveChangesAsync();
    }

    private async Task<Guid> CreateProjectAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var category = new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category
        {
            Id = Guid.NewGuid(),
            Name = "GridTestCategory-" + Guid.NewGuid()
        };
        db.Categories.Add(category);

        var project = new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Project
        {
            Id = Guid.NewGuid(),
            Name = "GridTestProject-" + Guid.NewGuid(),
            CategoryId = category.Id
        };
        db.Projects.Add(project);

        await db.SaveChangesAsync();
        return project.Id;
    }

    /// <summary>
    /// Seeds a real AspNetUsers row so that <c>IUserLookupService.ExistsAsync</c> (used by
    /// AssignRoleToUserCommandHandler / AssignPermissionToUserCommandHandler) succeeds.
    /// Returns the new user's Id.
    /// </summary>
    private async Task<Guid> CreateUserAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();

        var id = Guid.NewGuid();
        var user = new IdentityUser
        {
            Id = id.ToString(),
            UserName = "grid-test-user-" + id,
            NormalizedUserName = ("grid-test-user-" + id).ToUpperInvariant(),
            Email = $"grid-test-{id}@example.com",
            NormalizedEmail = $"GRID-TEST-{id}@EXAMPLE.COM".ToUpperInvariant()
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return id;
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
/// Dedicated <see cref="WebApplicationFactory{TEntryPoint}"/> for the Priority 9.2-9.6
/// grid/user-role endpoint tests, using its own named in-memory database so it does not
/// interfere with other permission-related test classes running in parallel.
/// </summary>
public class UserRoleAndGridTestWebAppFactory : WebApplicationFactory<Program>
{
    public UserRoleAndGridTestWebAppFactory()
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
                options.UseInMemoryDatabase("UserRoleAndGridEndpointsTests"));

            services.RemoveAll<DbContextOptions<AuthenticationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AuthenticationDbContext>>();

            services.AddDbContext<AuthenticationDbContext>(options =>
                options.UseInMemoryDatabase("UserRoleAndGridEndpointsTests_Auth"));

            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            });
        });
    }
}
