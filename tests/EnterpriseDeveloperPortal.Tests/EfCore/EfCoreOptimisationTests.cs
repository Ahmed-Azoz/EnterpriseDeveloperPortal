using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;
using InfraEntities = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.EfCore;

/// <summary>
/// Verifies EF Core optimisation patterns: server-side filters, AsNoTracking, and
/// read-only vs tracked lookups.  The ProjectIntegration entity has been removed and
/// replaced with typed environment entities; its tests have been migrated accordingly.
/// </summary>
public class EfCoreOptimisationTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static ApplicationDbContext BuildContext(string dbName)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(opts);
    }

    // ── AuditRepository.GetByIdAsync ──────────────────────────────────────────

    [Fact(DisplayName = "AuditRepository.GetByIdAsync returns the matching record by its primary key")]
    public async Task AuditRepository_GetByIdAsync_ReturnsSingleRecord()
    {
        var dbName   = Guid.NewGuid().ToString();
        var targetId = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Audits.AddRange(
                new InfraEntities.AuditRecord { Id = targetId, EventType = "Administration", Timestamp = DateTime.UtcNow },
                new InfraEntities.AuditRecord { Id = Guid.NewGuid(), EventType = "Administration", Timestamp = DateTime.UtcNow });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo   = new AuditRepository(ctx);
            var result = await repo.GetByIdAsync(targetId);

            Assert.NotNull(result);
            Assert.Equal(targetId, result.Id);
        }
    }

    [Fact(DisplayName = "AuditRepository.GetByIdAsync returns null when ID does not exist")]
    public async Task AuditRepository_GetByIdAsync_ReturnsNullForMissingId()
    {
        var dbName = Guid.NewGuid().ToString();

        await using var ctx = BuildContext(dbName);
        var repo   = new AuditRepository(ctx);
        var result = await repo.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    // ── ProjectEnvironmentRepository.GetByProjectIdAsync ─────────────────────

    [Fact(DisplayName = "ProjectEnvironmentRepository.GetByProjectIdAsync returns only environments for the requested project")]
    public async Task ProjectEnvironmentRepository_GetByProjectIdAsync_FiltersServerSide()
    {
        var dbName    = Guid.NewGuid().ToString();
        var projectA  = Guid.NewGuid();
        var projectB  = Guid.NewGuid();
        var envA1     = Guid.NewGuid();
        var envA2     = Guid.NewGuid();
        var envB1     = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.ProjectEnvironments.AddRange(
                new Infrastructure.Persistence.Entities.ProjectEnvironment
                {
                    Id = envA1, ProjectId = projectA,
                    EnvironmentType = EnvironmentType.Production, Name = "Production"
                },
                new Infrastructure.Persistence.Entities.ProjectEnvironment
                {
                    Id = envA2, ProjectId = projectA,
                    EnvironmentType = EnvironmentType.PreProduction, Name = "Pre-Production"
                },
                new Infrastructure.Persistence.Entities.ProjectEnvironment
                {
                    Id = envB1, ProjectId = projectB,
                    EnvironmentType = EnvironmentType.Production, Name = "Production"
                });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo   = new ProjectEnvironmentRepository(ctx);
            var result = await repo.GetByProjectIdAsync(projectA);

            Assert.Equal(2, result.Count);
            Assert.All(result, e => Assert.Equal(projectA, e.ProjectId));
        }
    }

    [Fact(DisplayName = "ProjectEnvironmentRepository.GetByProjectIdAsync returns empty list when no environments match")]
    public async Task ProjectEnvironmentRepository_GetByProjectIdAsync_ReturnsEmptyForUnknownProject()
    {
        var dbName = Guid.NewGuid().ToString();

        await using var ctx  = BuildContext(dbName);
        var repo   = new ProjectEnvironmentRepository(ctx);
        var result = await repo.GetByProjectIdAsync(Guid.NewGuid());

        Assert.Empty(result);
    }

    [Fact(DisplayName = "ProjectEnvironmentRepository.GetByProjectIdAsync excludes soft-deleted environments")]
    public async Task ProjectEnvironmentRepository_GetByProjectIdAsync_ExcludesSoftDeleted()
    {
        var dbName    = Guid.NewGuid().ToString();
        var projectId = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.ProjectEnvironments.AddRange(
                new Infrastructure.Persistence.Entities.ProjectEnvironment
                {
                    Id = Guid.NewGuid(), ProjectId = projectId,
                    EnvironmentType = EnvironmentType.Production, Name = "Production"
                },
                new Infrastructure.Persistence.Entities.ProjectEnvironment
                {
                    Id = Guid.NewGuid(), ProjectId = projectId,
                    EnvironmentType = EnvironmentType.PreProduction, Name = "Pre-Production",
                    IsDeleted = true
                });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo   = new ProjectEnvironmentRepository(ctx);
            var result = await repo.GetByProjectIdAsync(projectId);

            Assert.Single(result);
            Assert.Equal(EnvironmentType.Production, result[0].EnvironmentType);
        }
    }

    // ── SettingRepository read-only ───────────────────────────────────────────

    [Fact(DisplayName = "SettingRepository.GetByIdReadOnlyAsync leaves no tracked entries in the ChangeTracker")]
    public async Task SettingRepository_GetByIdReadOnlyAsync_IsUntracked()
    {
        var dbName = Guid.NewGuid().ToString();
        var id     = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Set<InfraEntities.SettingRecord>().Add(new InfraEntities.SettingRecord { Id = id, Key = "ro-key", Value = "ro-val" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo   = new SettingRepository(ctx);
            var entity = await repo.GetByIdReadOnlyAsync(id);
            Assert.NotNull(entity);
            Assert.Equal("ro-key", entity.Key);
            Assert.Equal(0, ctx.ChangeTracker.Entries().Count());
        }
    }

    // ── DesignTimeDbContextFactory ────────────────────────────────────────────

    [Fact(DisplayName = "DesignTimeDbContextFactory creates a context from the ConnectionStrings__DefaultConnection env var")]
    public void DesignTimeDbContextFactory_CreatesContextFromEnvVar()
    {
        var saved = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        try
        {
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__DefaultConnection",
                "Server=localhost;Database=DesignTimeTest;TrustServerCertificate=True;User Id=sa;Password=test");

            var factory = new DesignTimeDbContextFactory();
            var ctx     = factory.CreateDbContext(Array.Empty<string>());

            Assert.NotNull(ctx);
            ctx.Dispose();
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", saved);
        }
    }
}
