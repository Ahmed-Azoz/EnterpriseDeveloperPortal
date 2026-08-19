using EnterpriseDeveloperPortal.Application.Authorization;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Authorization;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Confirms that API resources (<c>ResourceType.API</c>) are authorized through the
/// SAME <see cref="AuthorizationEngine"/> and tiered precedence used for Table/View
/// resources — no second authorization model is introduced for Priority 10.
/// Precedence: Direct User Deny &gt; Direct User Allow &gt; Role Deny &gt; Role Allow &gt; Default Deny.
/// </summary>
public class ApiResourceAuthorizationTests
{
    private const string Op           = "GET";
    private const string ResourceType = "API";
    private const string ResourceName = "/orders";

    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"ApiResourceAuth_{name}_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static AuthorizationEngine CreateEngine(ApplicationDbContext db) =>
        new(db, NullLogger<AuthorizationEngine>.Instance);

    private static PermissionRecord DirectPermission(Guid userId, PermissionEffect effect, int priority, Guid? projectId = null, string resourceName = ResourceName) => new()
    {
        Id                 = Guid.NewGuid(),
        SubjectUserId      = userId,
        ProjectId          = projectId,
        ResourceType       = ResourceType,
        ResourceIdentifier = resourceName,
        Action             = Op,
        Effect             = (int)effect,
        Priority           = priority,
    };

    private static async Task<PermissionRecord> SeedRolePermissionAsync(
        ApplicationDbContext db, Guid userId, PermissionEffect effect, int priority, Guid? projectId = null, string resourceName = ResourceName)
    {
        var role = new RoleRecord { Id = Guid.NewGuid(), Name = $"Role_{Guid.NewGuid():N}", ProjectId = projectId };
        var permission = new PermissionRecord
        {
            Id                 = Guid.NewGuid(),
            SubjectUserId      = null,
            ProjectId          = projectId,
            ResourceType       = ResourceType,
            ResourceIdentifier = resourceName,
            Action             = Op,
            Effect             = (int)effect,
            Priority           = priority,
        };

        db.Roles.Add(role);
        db.Permissions.Add(permission);
        db.RolePermissions.Add(new RolePermissionRecord { RoleId = role.Id, PermissionId = permission.Id });
        db.UserRoles.Add(new UserRoleRecord { Id = Guid.NewGuid(), UserId = userId, RoleId = role.Id });

        await db.SaveChangesAsync();
        return permission;
    }

    private static AuthorizationRequest Request(Guid userId, Guid? projectId = null, string resourceName = ResourceName) => new()
    {
        UserId       = userId,
        Operation    = Op,
        ResourceType = ResourceType,
        ResourceName = resourceName,
        ProjectId    = projectId,
    };

    [Fact]
    public async Task DirectUserAllow_GrantsAccessToApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectUserAllow_GrantsAccessToApiResource));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task DirectUserDeny_BlocksAccessToApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectUserDeny_BlocksAccessToApiResource));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Deny, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task RoleAllow_GrantsAccessToApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(RoleAllow_GrantsAccessToApiResource));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 1, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task RoleDeny_BlocksAccessToApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(RoleDeny_BlocksAccessToApiResource));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 1, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task DirectDeny_BeatsDirectAllow_ForApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectDeny_BeatsDirectAllow_ForApiResource));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Deny, priority: 1, projectId: projectId));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task DirectAllow_BeatsRoleDeny_ForApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectAllow_BeatsRoleDeny_ForApiResource));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 999, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task RoleDeny_BeatsRoleAllow_ForApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(RoleDeny_BeatsRoleAllow_ForApiResource));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 1, projectId: projectId);
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 999, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task NoPermissions_DefaultDeny_ForApiResource()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(NoPermissions_DefaultDeny_ForApiResource));

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task CrossProjectDirectAllow_DoesNotLeakToOtherProject()
    {
        var userId    = Guid.NewGuid();
        var grantedTo = Guid.NewGuid();
        var requested = Guid.NewGuid();
        using var db = CreateDb(nameof(CrossProjectDirectAllow_DoesNotLeakToOtherProject));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: grantedTo));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId: requested));

        Assert.False(result.IsAllowed);
    }
}
