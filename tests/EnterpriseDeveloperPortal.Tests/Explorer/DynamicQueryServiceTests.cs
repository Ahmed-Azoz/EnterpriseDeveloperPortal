using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Infrastructure.Explorer;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Tests.Explorer;

public class DynamicQueryServiceTests
{
    private static ApplicationDbContext BuildContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static DynamicQueryService BuildService(ApplicationDbContext ctx, IEnumerable<string> permissions)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.Permissions).Returns(permissions);
        return new DynamicQueryService(ctx, currentUser.Object);
    }

    // ── happy path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Query_KnownEntity_ReturnsPagedDictionaries()
    {
        await using var ctx = BuildContext("test_explorer_query");
        ctx.Set<Category>().Add(new Category { Id = Guid.NewGuid(), Name = "Cat1" });
        await ctx.SaveChangesAsync();

        var svc = BuildService(ctx, new[] { "Category:Query" });
        var request = new ExplorerQueryRequest
        {
            EntityName = "Category",
            Pagination = new Pagination { Page = 1, PageSize = 10 }
        };

        var result = await svc.QueryAsync(request);

        result.Succeeded.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().HaveCountGreaterOrEqualTo(1);

        // Results are plain dictionaries — no persistence entity type escapes the service.
        result.Value.Items[0].Should().ContainKey("Name");
        result.Value.Items[0]["Name"].Should().Be("Cat1");
    }

    [Fact]
    public async Task Query_SupportsCaseInsensitiveEntityName()
    {
        await using var ctx = BuildContext("test_explorer_case");
        ctx.Set<Category>().Add(new Category { Id = Guid.NewGuid(), Name = "CaseTest" });
        await ctx.SaveChangesAsync();

        var svc = BuildService(ctx, new[] { "Category:Query" });
        var request = new ExplorerQueryRequest
        {
            EntityName = "CATEGORY",          // upper-case key
            Pagination = new Pagination { Page = 1, PageSize = 10 }
        };

        var result = await svc.QueryAsync(request);
        result.Succeeded.Should().BeTrue();
    }

    // ── error / permission cases ──────────────────────────────────────────────

    [Fact]
    public async Task Query_UnknownEntity_ReturnsFailure()
    {
        await using var ctx = BuildContext("test_explorer_unknown");
        var svc = BuildService(ctx, new[] { "*:*" });
        var request = new ExplorerQueryRequest { EntityName = "NonExistentTable" };

        var result = await svc.QueryAsync(request);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainMatch("*NonExistentTable*");
    }

    [Fact]
    public async Task Query_WithoutPermission_ReturnsForbidden()
    {
        await using var ctx = BuildContext("test_explorer_forbidden");
        var svc = BuildService(ctx, Enumerable.Empty<string>());   // no permissions at all
        var request = new ExplorerQueryRequest { EntityName = "Category" };

        var result = await svc.QueryAsync(request);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainMatch("*orbidden*");
    }
}
