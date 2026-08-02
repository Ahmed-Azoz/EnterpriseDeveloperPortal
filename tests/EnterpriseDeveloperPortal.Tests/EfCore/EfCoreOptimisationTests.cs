using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.EfCore;

/// <summary>
/// Verifies the EF Core optimisation changes introduced in Task #13:
/// server-side point-lookups, server-side WHERE filters, and AsNoTracking behaviour.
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
        var dbName = Guid.NewGuid().ToString();
        var targetId = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Audits.AddRange(
                new AuditEntity { Id = targetId, EventType = "Administration", Timestamp = DateTime.UtcNow },
                new AuditEntity { Id = Guid.NewGuid(), EventType = "Administration", Timestamp = DateTime.UtcNow });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo = new AuditRepository(ctx);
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
        var repo = new AuditRepository(ctx);
        var result = await repo.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    // ── ProjectIntegrationRepository.GetForProjectAsync ───────────────────────

    [Fact(DisplayName = "ProjectIntegrationRepository.GetForProjectAsync returns only the requested project's integrations")]
    public async Task ProjectIntegrationRepository_GetForProjectAsync_FiltersServerSide()
    {
        var dbName = Guid.NewGuid().ToString();
        var projectA = Guid.NewGuid();
        var projectB = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.ProjectIntegrations.AddRange(
                new ProjectIntegration { Id = Guid.NewGuid(), ProjectId = projectA, IntegrationType = "GitHub" },
                new ProjectIntegration { Id = Guid.NewGuid(), ProjectId = projectA, IntegrationType = "Jira" },
                new ProjectIntegration { Id = Guid.NewGuid(), ProjectId = projectB, IntegrationType = "Slack" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo = new ProjectIntegrationRepository(ctx);
            var result = await repo.GetForProjectAsync(projectA);

            Assert.Equal(2, result.Count);
            Assert.All(result, i => Assert.Equal(projectA, i.ProjectId));
        }
    }

    [Fact(DisplayName = "ProjectIntegrationRepository.GetForProjectAsync returns empty list when no integrations match")]
    public async Task ProjectIntegrationRepository_GetForProjectAsync_ReturnsEmptyWhenNoMatch()
    {
        var dbName = Guid.NewGuid().ToString();

        await using var ctx = BuildContext(dbName);
        var repo = new ProjectIntegrationRepository(ctx);
        var result = await repo.GetForProjectAsync(Guid.NewGuid());

        Assert.Empty(result);
    }

    // ── GetAuditByIdQueryHandler — server-side lookup wiring ─────────────────

    [Fact(DisplayName = "GetAuditByIdQueryHandler returns the correct audit DTO by ID")]
    public async Task GetAuditByIdQueryHandler_ReturnsDtoForExistingId()
    {
        var dbName = Guid.NewGuid().ToString();
        var id = Guid.NewGuid();
        var ts = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc);

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Audits.Add(new AuditEntity { Id = id, EventType = "Administration", Timestamp = ts, UserName = "alice" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo    = new AuditRepository(ctx);
            var handler = new GetAuditByIdQueryHandler(repo);
            var dto     = await handler.Handle(new GetAuditByIdQuery(id), CancellationToken.None);

            Assert.NotNull(dto);
            Assert.Equal(id, dto.Id);
            Assert.Equal("alice", dto.UserName);
        }
    }

    [Fact(DisplayName = "GetAuditByIdQueryHandler returns null when the ID is not found")]
    public async Task GetAuditByIdQueryHandler_ReturnsNullForMissingId()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var ctx = BuildContext(dbName);
        var repo    = new AuditRepository(ctx);
        var handler = new GetAuditByIdQueryHandler(repo);
        var dto     = await handler.Handle(new GetAuditByIdQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(dto);
    }

    // ── GetProjectIntegrationsQueryHandler — server-side filter wiring ────────

    [Fact(DisplayName = "GetProjectIntegrationsQueryHandler returns only integrations for the requested project")]
    public async Task GetProjectIntegrationsQueryHandler_FiltersToRequestedProject()
    {
        var dbName  = Guid.NewGuid().ToString();
        var projId  = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.ProjectIntegrations.AddRange(
                new ProjectIntegration { Id = Guid.NewGuid(), ProjectId = projId,  IntegrationType = "GitHub" },
                new ProjectIntegration { Id = Guid.NewGuid(), ProjectId = otherId, IntegrationType = "Jira" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo    = new ProjectIntegrationRepository(ctx);
            var handler = new GetProjectIntegrationsQueryHandler(repo);
            var result  = await handler.Handle(
                new GetProjectIntegrationsQuery(projId), CancellationToken.None);

            Assert.True(result.Succeeded);
            Assert.Single(result.Value!);
            Assert.Equal("GitHub", result.Value![0].IntegrationType);
        }
    }

    // ── Command paths — tracked methods remain correct ────────────────────────

    [Fact(DisplayName = "SettingRepository tracked GetByIdAsync still returns entity for command use")]
    public async Task SettingRepository_TrackedGetById_ReturnsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        var id = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Set<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity>()
               .Add(new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity
               { Id = id, Key = "k", Value = "v" });
            await ctx.SaveChangesAsync();
        }

        // Verify UpdateAsync after GetByIdAsync still persists changes correctly.
        await using (var ctx = BuildContext(dbName))
        {
            var repo = new SettingRepository(ctx);
            var existing = await repo.GetByIdAsync(id);
            Assert.NotNull(existing);

            existing.Value = "updated";
            await repo.UpdateAsync(existing);
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var setting = await ctx
                .Set<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity>()
                .FindAsync(id);
            Assert.Equal("updated", setting!.Value);
        }
    }

    [Fact(DisplayName = "RoleRepository tracked GetByIdAsync still returns entity for command use")]
    public async Task RoleRepository_TrackedGetById_ReturnsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        var id = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Set<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.RoleEntity>()
               .Add(new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.RoleEntity
               { Id = id, Name = "Viewer" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo = new RoleRepository(ctx);
            var entity = await repo.GetByIdAsync(id);
            Assert.NotNull(entity);
            Assert.Equal("Viewer", entity.Name);
        }
    }

    [Fact(DisplayName = "Read-only GetByIdReadOnlyAsync returns untracked entity for query use")]
    public async Task SettingRepository_ReadOnlyGetById_ReturnsEntity()
    {
        var dbName = Guid.NewGuid().ToString();
        var id = Guid.NewGuid();

        await using (var ctx = BuildContext(dbName))
        {
            ctx.Set<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity>()
               .Add(new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.SettingEntity
               { Id = id, Key = "ro-key", Value = "ro-val" });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = BuildContext(dbName))
        {
            var repo = new SettingRepository(ctx);
            var entity = await repo.GetByIdReadOnlyAsync(id);
            Assert.NotNull(entity);
            Assert.Equal("ro-key", entity.Key);
            // No tracked entries — context is clean after a read-only lookup.
            Assert.Equal(0, ctx.ChangeTracker.Entries().Count());
        }
    }

    // ── DesignTimeDbContextFactory — environment-variable path ───────────────

    [Fact(DisplayName = "DesignTimeDbContextFactory creates a context from the ConnectionStrings__DefaultConnection env var")]
    public void DesignTimeDbContextFactory_CreatesContextFromEnvVar()
    {
        // Inject a SQL Server connection string via the environment variable (the factory's
        // preferred source). No actual database connection is made — we just verify that
        // DesignTimeDbContextFactory can construct an ApplicationDbContext without throwing.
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
