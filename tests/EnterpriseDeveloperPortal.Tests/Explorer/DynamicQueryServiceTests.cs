using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Explorer;

public class DynamicQueryServiceTests
{
    [Fact]
    public async Task Query_ReturnsPagedResults()
    {
        var options = new DbContextOptionsBuilder<EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "test_explorer_db")
            .Options;

        await using var context = new EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext(options);
        // seed a simple entity type - use Category
        context.Set<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category>().Add(new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category { Id = Guid.NewGuid(), Name = "Cat1" });
        await context.SaveChangesAsync();

        var currentUser = new Moq.Mock<EnterpriseDeveloperPortal.Application.Common.Interfaces.ICurrentUserService>();
        currentUser.Setup(c => c.Permissions).Returns(new[] { "Category:Query" });

        var svc = new EnterpriseDeveloperPortal.Infrastructure.Explorer.DynamicQueryService(context, currentUser.Object);
        var request = new EnterpriseDeveloperPortal.Application.Explorer.QueryRequest<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category> { Pagination = new EnterpriseDeveloperPortal.Application.Explorer.Pagination { Page = 1, PageSize = 10 } };

        var result = await svc.QueryAsync(request);
        result.Succeeded.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().HaveCountGreaterOrEqualTo(1);
    }
}
