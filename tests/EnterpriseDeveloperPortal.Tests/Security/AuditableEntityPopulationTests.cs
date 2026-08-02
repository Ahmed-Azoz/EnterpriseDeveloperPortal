using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Unit tests that verify <see cref="ApplicationDbContext.SaveChangesAsync"/> populates
/// <c>CreatedBy</c> and <c>LastModifiedBy</c> on <see cref="AuditableEntity{TKey}"/> instances
/// using the caller identity supplied by <see cref="ICurrentUserService"/>.
/// </summary>
public class AuditableEntityPopulationTests
{
    private static ApplicationDbContext BuildContext(ICurrentUserService? userService = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique DB per test
            .Options;
        return new ApplicationDbContext(opts, userService);
    }

    [Fact(DisplayName = "CreatedBy is set to the current user's identity on Add")]
    public async Task SaveChangesAsync_OnAdd_SetsCreatedBy()
    {
        const string expectedIdentity = "user-abc123";

        var userSvc = new Mock<ICurrentUserService>();
        userSvc.Setup(s => s.UserName).Returns(expectedIdentity);

        await using var ctx = BuildContext(userSvc.Object);
        ctx.Categories.Add(new Category { Name = "Test" });
        await ctx.SaveChangesAsync();

        var saved = await ctx.Categories.IgnoreQueryFilters().FirstAsync();
        Assert.Equal(expectedIdentity, saved.CreatedBy);
    }

    [Fact(DisplayName = "LastModifiedBy is updated to the current user's identity on Update")]
    public async Task SaveChangesAsync_OnUpdate_SetsLastModifiedBy()
    {
        const string modifier = "modifier-xyz";
        // Share a named in-memory database between the two context instances.
        var sharedDbName = Guid.NewGuid().ToString();
        var sharedOpts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(sharedDbName).Options;

        // Seed without a user service so CreatedBy is null.
        await using (var seed = new ApplicationDbContext(sharedOpts))
        {
            seed.Categories.Add(new Category { Name = "Original" });
            await seed.SaveChangesAsync();
        }

        // Re-open with a user identity and modify the record.
        var userSvc = new Mock<ICurrentUserService>();
        userSvc.Setup(s => s.UserName).Returns(modifier);

        await using var ctx = new ApplicationDbContext(sharedOpts, userSvc.Object);
        var cat = await ctx.Categories.IgnoreQueryFilters().FirstAsync();
        cat.Name = "Modified";
        await ctx.SaveChangesAsync();

        var updated = await ctx.Categories.IgnoreQueryFilters().FirstAsync();
        Assert.Equal(modifier, updated.LastModifiedBy);
    }

    [Fact(DisplayName = "CreatedBy uses the sub claim value (user ID) when no name claim is present")]
    public async Task SaveChangesAsync_WhenUserNameIsSubClaim_StillPopulatesCreatedBy()
    {
        // Simulate CurrentUserService returning a GUID string from the sub claim
        // — the real-world case when JwtService issues tokens with sub but no name.
        var userId = Guid.NewGuid().ToString();

        var userSvc = new Mock<ICurrentUserService>();
        userSvc.Setup(s => s.UserName).Returns(userId);

        await using var ctx = BuildContext(userSvc.Object);
        ctx.Categories.Add(new Category { Name = "Authored" });
        await ctx.SaveChangesAsync();

        var saved = await ctx.Categories.IgnoreQueryFilters().FirstAsync();
        Assert.Equal(userId, saved.CreatedBy);
        Assert.True(saved.CreationTime > default(DateTime));
    }

    [Fact(DisplayName = "No user service injected — CreatedBy remains null (design-time / test safety)")]
    public async Task SaveChangesAsync_WithoutUserService_CreatedByIsNull()
    {
        await using var ctx = BuildContext(userService: null);
        ctx.Categories.Add(new Category { Name = "Anonymous" });
        await ctx.SaveChangesAsync();

        var saved = await ctx.Categories.IgnoreQueryFilters().FirstAsync();
        Assert.Null(saved.CreatedBy);
        // Timestamp is still set — populated from DateTime.UtcNow regardless of user service.
        Assert.True(saved.CreationTime > default(DateTime));
    }
}
