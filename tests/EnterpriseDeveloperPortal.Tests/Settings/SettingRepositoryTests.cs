using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Settings;

public class SettingRepositoryTests
{
    [Fact]
    public async Task AddAndGetSetting_InMemory_ShouldWork()
    {
        var options = new DbContextOptionsBuilder<EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "test_settings_db")
            .Options;

        await using var context = new EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext(options);
        var repo = new EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories.SettingRepository(context);

        var setting = new EnterpriseDeveloperPortal.Domain.Entities.Setting { Id = Guid.NewGuid(), Key = "site.name", Value = "Test site" };
        await repo.AddAsync(setting);
        await context.SaveChangesAsync();

        var fetched = await repo.GetByKeyAsync("site.name");
        fetched.Should().NotBeNull();
        fetched!.Key.Should().Be("site.name");
        fetched.Value.Should().Be("Test site");
    }
}
