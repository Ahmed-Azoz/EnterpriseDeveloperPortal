using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using EnterpriseDeveloperPortal.Application.SavedOperations;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

namespace EnterpriseDeveloperPortal.Tests.SavedOperations;

public class SavedOperationRepositoryIdTests
{
    private static ApplicationDbContext NewContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task AddAsync_PopulatesGeneratedId_OnTheCallerObject()
    {
        await using var context = NewContext(nameof(AddAsync_PopulatesGeneratedId_OnTheCallerObject));
        var repo = new SavedOperationRepository(context);
        var userId = Guid.NewGuid();

        var operation = new SavedOperation
        {
            UserId = userId,
            Type = SavedOperationType.SqlQuery,
            Name = "My Query",
            OperationData = "{\"sql\":\"SELECT 1\"}",
        };

        operation.Id.Should().Be(Guid.Empty);

        await repo.AddAsync(operation);

        operation.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task AddAsync_ThenGetByUser_ReturnsTheSameId()
    {
        await using var context = NewContext(nameof(AddAsync_ThenGetByUser_ReturnsTheSameId));
        var repo = new SavedOperationRepository(context);
        var userId = Guid.NewGuid();

        var operation = new SavedOperation
        {
            UserId = userId,
            Type = SavedOperationType.ApiRequest,
            Name = "My API Op",
            OperationData = "{\"path\":\"/api/v1/Health\"}",
        };

        await repo.AddAsync(operation);
        var persistedId = operation.Id;

        var all = await repo.GetByUserAsync(userId);
        all.Should().ContainSingle(o => o.Id == persistedId);
    }

    [Fact]
    public async Task AddAsync_ThenToggleFavoriteById_UpdatesTheSamePersistedRecord()
    {
        await using var context = NewContext(nameof(AddAsync_ThenToggleFavoriteById_UpdatesTheSamePersistedRecord));
        var repo = new SavedOperationRepository(context);
        var userId = Guid.NewGuid();

        var operation = new SavedOperation
        {
            UserId = userId,
            Type = SavedOperationType.SqlQuery,
            Name = "Touchable Op",
            OperationData = "{}",
        };

        await repo.AddAsync(operation);
        var persistedId = operation.Id;
        persistedId.Should().NotBe(Guid.Empty);

        // Simulate the PATCH .../{id}/favorite flow: the returned ID must be usable immediately.
        var fetched = await repo.GetByIdAsync(persistedId);
        fetched.Should().NotBeNull();
        fetched!.IsFavorite = !fetched.IsFavorite;
        await repo.UpdateAsync(fetched);

        var refetched = await repo.GetByIdAsync(persistedId);
        refetched!.IsFavorite.Should().Be(fetched.IsFavorite);
    }
}
