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
/// Verifies the centralized "admin" administrator override implemented by
/// <see cref="AuthorizationEngine"/>: the authenticated user whose <c>UserName</c> is
/// exactly "admin" (case-insensitive) must always be allowed, regardless of whether any
/// explicit permission record exists, while every other user continues to be evaluated
/// through the existing deterministic permission precedence unchanged.
/// </summary>
public class AuthorizationEngineAdminBypassTests
{
    private const string Op           = "SELECT";
    private const string ResourceType = "Table";
    private const string ResourceName = "Orders";

    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"AuthEngineAdminBypass_{name}_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static AuthorizationEngine CreateEngine(ApplicationDbContext db) =>
        new(db, NullLogger<AuthorizationEngine>.Instance);

    [Fact]
    public async Task Admin_IsAllowed_WithNoPermissionRecordsAtAll()
    {
        using var db = CreateDb(nameof(Admin_IsAllowed_WithNoPermissionRecordsAtAll));
        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "admin",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
            ProjectId    = Guid.NewGuid(),
        });

        Assert.True(result.IsAllowed);
    }

    [Theory]
    [InlineData("SELECT", "Table")]
    [InlineData("UPDATE", "Table")]
    [InlineData("DELETE", "Table")]
    [InlineData("GET", "API")]
    [InlineData("POST", "API")]
    [InlineData("PUT", "API")]
    [InlineData("PATCH", "API")]
    [InlineData("DELETE", "API")]
    [InlineData("OPTIONS", "API")]
    [InlineData("HEAD", "API")]
    public async Task Admin_IsAllowed_ForEveryOperationAndResourceType(string operation, string resourceType)
    {
        using var db = CreateDb($"{nameof(Admin_IsAllowed_ForEveryOperationAndResourceType)}_{operation}_{resourceType}");
        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "admin",
            Operation    = operation,
            ResourceType = resourceType,
            ResourceName = "AnyResource",
            ProjectId    = Guid.NewGuid(),
            EnvironmentId = Guid.NewGuid(),
        });

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task Admin_IsAllowed_EvenWithExplicitDenyRecordForSomeoneElse()
    {
        using var db = CreateDb(nameof(Admin_IsAllowed_EvenWithExplicitDenyRecordForSomeoneElse));
        var otherUserId = Guid.NewGuid();
        db.Permissions.Add(new PermissionRecord
        {
            Id                 = Guid.NewGuid(),
            SubjectUserId      = otherUserId,
            ResourceType       = ResourceType,
            ResourceIdentifier = ResourceName,
            Action             = Op,
            Effect             = (int)PermissionEffect.Deny,
            Priority           = 1,
        });
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "admin",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
        });

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task Admin_UserNameMatch_IsCaseInsensitive()
    {
        using var db = CreateDb(nameof(Admin_UserNameMatch_IsCaseInsensitive));
        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "ADMIN",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
        });

        Assert.True(result.IsAllowed);
    }

    // ── Regression: non-admin users must NOT receive the bypass ────────────

    [Fact]
    public async Task UserWhoseNameContainsAdmin_IsNotGrantedBypass_AndIsDeniedWithoutPermission()
    {
        using var db = CreateDb(nameof(UserWhoseNameContainsAdmin_IsNotGrantedBypass_AndIsDeniedWithoutPermission));
        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "administrator99",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
        });

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task NormalUser_WithoutPermission_IsDenied()
    {
        using var db = CreateDb(nameof(NormalUser_WithoutPermission_IsDenied));
        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = Guid.NewGuid(),
            UserName     = "regularuser",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
        });

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task NormalUser_WithExplicitAllow_IsAllowed()
    {
        using var db = CreateDb(nameof(NormalUser_WithExplicitAllow_IsAllowed));
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        db.Permissions.Add(new PermissionRecord
        {
            Id                 = Guid.NewGuid(),
            SubjectUserId      = userId,
            ProjectId          = projectId,
            ResourceType       = ResourceType,
            ResourceIdentifier = ResourceName,
            Action             = Op,
            Effect             = (int)PermissionEffect.Allow,
            Priority           = 1,
        });
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = userId,
            UserName     = "regularuser",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
            ProjectId    = projectId,
        });

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task NormalUser_WithExplicitDeny_IsDenied()
    {
        using var db = CreateDb(nameof(NormalUser_WithExplicitDeny_IsDenied));
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        db.Permissions.Add(new PermissionRecord
        {
            Id                 = Guid.NewGuid(),
            SubjectUserId      = userId,
            ProjectId          = projectId,
            ResourceType       = ResourceType,
            ResourceIdentifier = ResourceName,
            Action             = Op,
            Effect             = (int)PermissionEffect.Deny,
            Priority           = 1,
        });
        await db.SaveChangesAsync();

        var result = await CreateEngine(db).EvaluateAsync(new AuthorizationRequest
        {
            UserId       = userId,
            UserName     = "regularuser",
            Operation    = Op,
            ResourceType = ResourceType,
            ResourceName = ResourceName,
            ProjectId    = projectId,
        });

        Assert.False(result.IsAllowed);
    }
}
