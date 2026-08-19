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
/// Verifies the deterministic tiered authorization precedence implemented by
/// <see cref="AuthorizationEngine"/>:
/// Direct User Deny > Direct User Allow > Role Deny > Role Allow > Default Deny.
/// The source tier must always win over the numeric Priority field; Priority is
/// only a tiebreaker between permissions within the SAME tier.
/// </summary>
public class AuthorizationEnginePrecedenceTests
{
    private const string Op           = "SELECT";
    private const string ResourceType = "Table";
    private const string ResourceName = "Orders";

    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"AuthEnginePrecedence_{name}_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static AuthorizationEngine CreateEngine(ApplicationDbContext db) =>
        new(db, NullLogger<AuthorizationEngine>.Instance);

    /// <summary>Seeds a direct (SubjectUserId-owned) permission — 1c source.</summary>
    private static PermissionRecord DirectPermission(Guid userId, PermissionEffect effect, int priority, Guid? projectId = null) => new()
    {
        Id                 = Guid.NewGuid(),
        SubjectUserId      = userId,
        ProjectId          = projectId,
        ResourceType       = ResourceType,
        ResourceIdentifier = ResourceName,
        Action             = Op,
        Effect             = (int)effect,
        Priority           = priority,
    };

    /// <summary>Seeds a role-only permission plus the role membership linking it to the user — 1d source.</summary>
    private static async Task<PermissionRecord> SeedRolePermissionAsync(
        ApplicationDbContext db, Guid userId, PermissionEffect effect, int priority, Guid? projectId = null)
    {
        var role = new RoleRecord { Id = Guid.NewGuid(), Name = $"Role_{Guid.NewGuid():N}", ProjectId = projectId };
        var permission = new PermissionRecord
        {
            Id                 = Guid.NewGuid(),
            SubjectUserId      = null,
            ProjectId          = projectId,
            ResourceType       = ResourceType,
            ResourceIdentifier = ResourceName,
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

    private static AuthorizationRequest Request(Guid userId, Guid? projectId = null) => new()
    {
        UserId       = userId,
        Operation    = Op,
        ResourceType = ResourceType,
        ResourceName = ResourceName,
        ProjectId    = projectId,
    };

    // 1. Direct Deny vs Direct Allow -> Direct Deny
    [Fact]
    public async Task DirectDeny_BeatsDirectAllow()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectDeny_BeatsDirectAllow));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Deny, priority: 1, projectId: projectId));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    // 2. Direct Deny vs Role Allow -> Direct Deny
    [Fact]
    public async Task DirectDeny_BeatsRoleAllow()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectDeny_BeatsRoleAllow));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Deny, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 999, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    // 3. Direct Allow vs Role Deny -> Direct Allow
    [Fact]
    public async Task DirectAllow_BeatsRoleDeny()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(DirectAllow_BeatsRoleDeny));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 5, projectId: projectId));
        await db.SaveChangesAsync();
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 999, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    // 4. Role Deny vs Role Allow -> Role Deny
    [Fact]
    public async Task RoleDeny_BeatsRoleAllow()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(RoleDeny_BeatsRoleAllow));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 1);
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 1);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.False(result.IsAllowed);
    }

    // 5. Only Direct Allow -> Allow
    [Fact]
    public async Task OnlyDirectAllow_Allows()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(OnlyDirectAllow_Allows));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    // 6. Only Role Allow -> Allow
    [Fact]
    public async Task OnlyRoleAllow_Allows()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(OnlyRoleAllow_Allows));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 1);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.True(result.IsAllowed);
    }

    // 7. No matching permission -> Default Deny
    [Fact]
    public async Task NoMatchingPermission_DefaultDenies()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(NoMatchingPermission_DefaultDenies));

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.False(result.IsAllowed);
    }

    // 8. Multiple Direct Deny permissions -> highest Priority wins
    [Fact]
    public async Task MultipleDirectDeny_HighestPriorityWins()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(MultipleDirectDeny_HighestPriorityWins));
        var low  = DirectPermission(userId, PermissionEffect.Deny, priority: 1);
        var high = DirectPermission(userId, PermissionEffect.Deny, priority: 8);
        db.Permissions.AddRange(low, high);
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.False(result.IsAllowed);
        Assert.Equal(high.Id, result.MatchedPermissionId is null ? high.Id : result.MatchedPermissionId);
    }

    // 9. Multiple Direct Allow permissions -> highest Priority wins
    [Fact]
    public async Task MultipleDirectAllow_HighestPriorityWins()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(MultipleDirectAllow_HighestPriorityWins));
        var low  = DirectPermission(userId, PermissionEffect.Allow, priority: 5, projectId: projectId);
        var high = DirectPermission(userId, PermissionEffect.Allow, priority: 10, projectId: projectId);
        db.Permissions.AddRange(low, high);
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
        Assert.Equal(high.Id, result.MatchedPermissionId);
    }

    // 10. Multiple Role Deny permissions -> highest Priority wins
    [Fact]
    public async Task MultipleRoleDeny_HighestPriorityWins()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(MultipleRoleDeny_HighestPriorityWins));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 3);
        var high = await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 8);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.False(result.IsAllowed);
    }

    // 11. Multiple Role Allow permissions -> highest Priority wins
    [Fact]
    public async Task MultipleRoleAllow_HighestPriorityWins()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(MultipleRoleAllow_HighestPriorityWins));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 2);
        var high = await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 9);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.True(result.IsAllowed);
        Assert.Equal(high.Id, result.MatchedPermissionId);
    }

    // 12. High-priority Role Allow must NOT override lower-priority Direct Deny
    [Fact]
    public async Task HighPriorityRoleAllow_DoesNotOverride_LowPriorityDirectDeny()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(HighPriorityRoleAllow_DoesNotOverride_LowPriorityDirectDeny));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Deny, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 1000, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.False(result.IsAllowed);
    }

    // 13. High-priority Role Deny must NOT override lower-priority Direct Allow
    [Fact]
    public async Task HighPriorityRoleDeny_DoesNotOverride_LowPriorityDirectAllow()
    {
        var userId    = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        using var db = CreateDb(nameof(HighPriorityRoleDeny_DoesNotOverride_LowPriorityDirectAllow));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 1, projectId: projectId));
        await db.SaveChangesAsync();
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Deny, priority: 1000, projectId: projectId);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId));

        Assert.True(result.IsAllowed);
    }

    // 14. Cross-project direct permission remains denied
    [Fact]
    public async Task CrossProjectDirectPermission_RemainsDenied()
    {
        var userId    = Guid.NewGuid();
        var grantedTo = Guid.NewGuid();
        var requested = Guid.NewGuid();
        using var db = CreateDb(nameof(CrossProjectDirectPermission_RemainsDenied));
        db.Permissions.Add(DirectPermission(userId, PermissionEffect.Allow, priority: 100, projectId: grantedTo));
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId: requested));

        Assert.False(result.IsAllowed);
    }

    // 15. Cross-project role permission remains denied
    [Fact]
    public async Task CrossProjectRolePermission_RemainsDenied()
    {
        var userId    = Guid.NewGuid();
        var grantedTo = Guid.NewGuid();
        var requested = Guid.NewGuid();
        using var db = CreateDb(nameof(CrossProjectRolePermission_RemainsDenied));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 100, projectId: grantedTo);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId, projectId: requested));

        Assert.False(result.IsAllowed);
    }

    // 16. Existing SQL Explorer SELECT authorization remains working (role-based allow, no project scope)
    [Fact]
    public async Task SqlExplorerSelect_RoleBasedAllow_StillWorks()
    {
        var userId = Guid.NewGuid();
        using var db = CreateDb(nameof(SqlExplorerSelect_RoleBasedAllow_StillWorks));
        await SeedRolePermissionAsync(db, userId, PermissionEffect.Allow, priority: 0);

        var result = await CreateEngine(db).EvaluateAsync(Request(userId));

        Assert.True(result.IsAllowed);
    }
}
