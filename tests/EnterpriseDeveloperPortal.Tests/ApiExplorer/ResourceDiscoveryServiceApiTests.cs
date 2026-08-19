using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.ResourceDiscovery;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Covers <see cref="ResourceDiscoveryService.SyncApiResourcesAsync"/>: valid/invalid Swagger
/// handling, duplicate-resource upserts, <see cref="ResourceType.API"/> tagging, and
/// Project/Environment isolation (including identical resource identifiers across two
/// different projects remaining fully isolated).
/// </summary>
public class ResourceDiscoveryServiceApiTests
{
    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"ResourceDiscoveryApi_{name}_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ResourceDiscoveryService CreateService(
        ApplicationDbContext db,
        Domain.Entities.ProjectEnvironment env,
        SwaggerApiDto? swagger)
    {
        var envs = new Mock<IProjectEnvironmentRepository>();
        envs.Setup(e => e.GetByIdAsync(env.Id, It.IsAny<CancellationToken>())).ReturnsAsync(env);

        var swaggerReader = new Mock<ISwaggerReader>();
        swaggerReader.Setup(s => s.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(swagger);

        var schemaReader = new Mock<ISchemaReader>();
        var connectionFactory = new Mock<Application.Common.Interfaces.IDatabaseConnectionFactory>();

        return new ResourceDiscoveryService(
            envs.Object,
            connectionFactory.Object,
            schemaReader.Object,
            swaggerReader.Object,
            db,
            NullLogger<ResourceDiscoveryService>.Instance);
    }

    private static Domain.Entities.ProjectEnvironment Env(Guid projectId, Guid envId, string swaggerUrl) => new()
    {
        Id = envId,
        ProjectId = projectId,
        Name = "Production",
        IsActive = true,
        ApiConfiguration = new ProjectApiConfiguration { EnvironmentId = envId, SwaggerUrl = swaggerUrl },
    };

    private static SwaggerApiDto Swagger(params string[] paths) => new()
    {
        Url = "http://api.example.com/swagger.json",
        Operations = paths.Select(p => new SwaggerOperationDto { Path = p, Method = "GET", OperationId = p }).ToList(),
    };

    [Fact]
    public async Task ValidOpenApiDocument_DiscoversResources_TaggedAsApiType()
    {
        var projectId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var env = Env(projectId, envId, "http://api.example.com/swagger.json");
        using var db = CreateDb(nameof(ValidOpenApiDocument_DiscoversResources_TaggedAsApiType));
        var service = CreateService(db, env, Swagger("/orders", "/customers"));

        var result = await service.SyncApiResourcesAsync(envId);

        result.Success.Should().BeTrue();
        result.Added.Should().Be(2);
        var resources = db.Resources.Where(r => r.EnvironmentId == envId).ToList();
        resources.Should().HaveCount(2);
        resources.Should().OnlyContain(r => r.ResourceType == (int)ResourceType.API);
    }

    [Fact]
    public async Task InvalidSwagger_NullDocument_FailsSafely()
    {
        var projectId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var env = Env(projectId, envId, "http://api.example.com/swagger.json");
        using var db = CreateDb(nameof(InvalidSwagger_NullDocument_FailsSafely));
        var service = CreateService(db, env, swagger: null);

        var result = await service.SyncApiResourcesAsync(envId);

        result.Success.Should().BeFalse();
        result.Error.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task NoSwaggerUrlConfigured_FailsSafely()
    {
        var projectId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var env = Env(projectId, envId, swaggerUrl: null!);
        env.ApiConfiguration!.SwaggerUrl = null;
        using var db = CreateDb(nameof(NoSwaggerUrlConfigured_FailsSafely));
        var service = CreateService(db, env, swagger: null);

        var result = await service.SyncApiResourcesAsync(envId);

        result.Success.Should().BeFalse();
        result.Error.Should().Contain("Swagger");
    }

    [Fact]
    public async Task DuplicateResource_ResyncUpdatesInPlace_DoesNotDuplicate()
    {
        var projectId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var env = Env(projectId, envId, "http://api.example.com/swagger.json");
        using var db = CreateDb(nameof(DuplicateResource_ResyncUpdatesInPlace_DoesNotDuplicate));
        var service = CreateService(db, env, Swagger("/orders"));

        var first = await service.SyncApiResourcesAsync(envId);
        first.Added.Should().Be(1);

        var second = await service.SyncApiResourcesAsync(envId);
        second.Added.Should().Be(0);
        second.Updated.Should().Be(1);

        db.Resources.Count(r => r.EnvironmentId == envId && r.ResourceName == "/orders").Should().Be(1);
    }

    [Fact]
    public async Task SameResourceIdentifier_TwoDifferentProjects_RemainsIsolated()
    {
        var projectA = Guid.NewGuid();
        var projectB = Guid.NewGuid();
        var envA = Guid.NewGuid();
        var envB = Guid.NewGuid();

        using var db = CreateDb(nameof(SameResourceIdentifier_TwoDifferentProjects_RemainsIsolated));

        var serviceA = CreateService(db, Env(projectA, envA, "http://api.example.com/swagger.json"), Swagger("/orders"));
        await serviceA.SyncApiResourcesAsync(envA);

        var serviceB = CreateService(db, Env(projectB, envB, "http://api.example.com/swagger.json"), Swagger("/orders"));
        await serviceB.SyncApiResourcesAsync(envB);

        var resources = db.Resources.Where(r => r.ResourceName == "/orders").ToList();
        resources.Should().HaveCount(2);
        resources.Select(r => r.ProjectId).Should().BeEquivalentTo(new[] { projectA, projectB });
        resources.Select(r => r.EnvironmentId).Should().BeEquivalentTo(new[] { envA, envB });
    }

    [Fact]
    public async Task SameProject_DifferentEnvironments_RemainsIsolated()
    {
        var projectId = Guid.NewGuid();
        var envProd = Guid.NewGuid();
        var envStaging = Guid.NewGuid();

        using var db = CreateDb(nameof(SameProject_DifferentEnvironments_RemainsIsolated));

        var serviceProd = CreateService(db, Env(projectId, envProd, "http://api.example.com/swagger.json"), Swagger("/orders"));
        await serviceProd.SyncApiResourcesAsync(envProd);

        var serviceStaging = CreateService(db, Env(projectId, envStaging, "http://api.example.com/swagger.json"), Swagger("/orders"));
        await serviceStaging.SyncApiResourcesAsync(envStaging);

        var resources = db.Resources.Where(r => r.ProjectId == projectId && r.ResourceName == "/orders").ToList();
        resources.Should().HaveCount(2);
        resources.Select(r => r.EnvironmentId).Distinct().Should().HaveCount(2);
    }

    [Fact]
    public async Task SamePath_MultipleHttpMethods_CollapsesIntoSingleResource()
    {
        var projectId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var env = Env(projectId, envId, "http://api.example.com/swagger.json");
        using var db = CreateDb(nameof(SamePath_MultipleHttpMethods_CollapsesIntoSingleResource));

        var swagger = new SwaggerApiDto
        {
            Url = "http://api.example.com/swagger.json",
            Operations = new List<SwaggerOperationDto>
            {
                new() { Path = "/pet", Method = "GET", OperationId = "getPet" },
                new() { Path = "/pet", Method = "POST", OperationId = "createPet" },
                new() { Path = "/pet", Method = "DELETE", OperationId = "deletePet" },
            },
        };

        var service = CreateService(db, env, swagger);

        var result = await service.SyncApiResourcesAsync(envId);

        result.Success.Should().BeTrue();
        result.Added.Should().Be(1);
        db.Resources.Count(r => r.EnvironmentId == envId && r.ResourceName == "/pet").Should().Be(1);

        // Re-syncing should update, not duplicate or fail with a unique-key violation.
        var second = await service.SyncApiResourcesAsync(envId);
        second.Success.Should().BeTrue();
        second.Added.Should().Be(0);
        second.Updated.Should().Be(1);
        db.Resources.Count(r => r.EnvironmentId == envId && r.ResourceName == "/pet").Should().Be(1);
    }

    [Fact]
    public async Task EnvironmentNotFound_FailsSafely()
    {
        using var db = CreateDb(nameof(EnvironmentNotFound_FailsSafely));
        var missingEnvId = Guid.NewGuid();

        var envs = new Mock<IProjectEnvironmentRepository>();
        envs.Setup(e => e.GetByIdAsync(missingEnvId, It.IsAny<CancellationToken>())).ReturnsAsync((Domain.Entities.ProjectEnvironment?)null);
        var swaggerReader = new Mock<ISwaggerReader>();
        var schemaReader = new Mock<ISchemaReader>();
        var connectionFactory = new Mock<Application.Common.Interfaces.IDatabaseConnectionFactory>();

        var service = new ResourceDiscoveryService(
            envs.Object, connectionFactory.Object, schemaReader.Object, swaggerReader.Object, db,
            NullLogger<ResourceDiscoveryService>.Instance);

        var result = await service.SyncApiResourcesAsync(missingEnvId);

        result.Success.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }
}
