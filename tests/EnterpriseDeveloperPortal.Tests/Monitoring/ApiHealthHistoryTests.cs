using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;
using EnterpriseDeveloperPortal.Infrastructure.Monitoring;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

namespace EnterpriseDeveloperPortal.Tests.Monitoring;

public class ApiHealthHistoryTests
{
    private static ApplicationDbContext NewContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SuccessfulProbe_PersistsHistoryRecord_WithNoErrorMessage()
    {
        await using var context = NewContext(nameof(SuccessfulProbe_PersistsHistoryRecord_WithNoErrorMessage));
        var repo = new ApiHealthHistoryRepository(context);
        var envId = Guid.NewGuid();

        await repo.AddAsync(new ApiHealthHistoryEntry
        {
            EnvironmentId = envId,
            EnvironmentName = "Production",
            CheckedAt = DateTime.UtcNow,
            IsAvailable = true,
            ResponseTimeMs = 42,
            HttpStatusCode = 200,
            ConsecutiveFailures = 0,
            ErrorMessage = null,
        });
        await repo.SaveChangesAsync();

        var history = await repo.GetByEnvironmentAsync(envId);
        history.Should().HaveCount(1);
        history[0].IsAvailable.Should().BeTrue();
        history[0].HttpStatusCode.Should().Be(200);
        history[0].ResponseTimeMs.Should().Be(42);
        history[0].ConsecutiveFailures.Should().Be(0);
        history[0].ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task FailedProbe_PersistsHistoryRecord_WithSafeErrorMessage()
    {
        await using var context = NewContext(nameof(FailedProbe_PersistsHistoryRecord_WithSafeErrorMessage));
        var repo = new ApiHealthHistoryRepository(context);
        var envId = Guid.NewGuid();

        await repo.AddAsync(new ApiHealthHistoryEntry
        {
            EnvironmentId = envId,
            EnvironmentName = "Production",
            CheckedAt = DateTime.UtcNow,
            IsAvailable = false,
            ResponseTimeMs = 5000,
            HttpStatusCode = null,
            ConsecutiveFailures = 3,
            ErrorMessage = "Connection refused",
        });
        await repo.SaveChangesAsync();

        var history = await repo.GetByEnvironmentAsync(envId);
        history.Should().HaveCount(1);
        history[0].IsAvailable.Should().BeFalse();
        history[0].ConsecutiveFailures.Should().Be(3);
        history[0].ErrorMessage.Should().Be("Connection refused");

        // Sensitive-data protection: safe messages must not contain secrets/tokens/headers
        history[0].ErrorMessage.Should().NotContainAny("Authorization", "Bearer", "token", "password", "ConnectionString");
    }

    [Fact]
    public async Task HttpStatusCode_IsCaptured_WhenAvailable()
    {
        await using var context = NewContext(nameof(HttpStatusCode_IsCaptured_WhenAvailable));
        var repo = new ApiHealthHistoryRepository(context);
        var envId = Guid.NewGuid();

        await repo.AddAsync(new ApiHealthHistoryEntry
        {
            EnvironmentId = envId,
            EnvironmentName = "Production",
            CheckedAt = DateTime.UtcNow,
            IsAvailable = false,
            ResponseTimeMs = 100,
            HttpStatusCode = 503,
            ConsecutiveFailures = 1,
            ErrorMessage = "HTTP 503 Service Unavailable",
        });
        await repo.SaveChangesAsync();

        var history = await repo.GetByEnvironmentAsync(envId);
        history[0].HttpStatusCode.Should().Be(503);
    }

    [Theory]
    [InlineData(typeof(TaskCanceledException), "Request timed out")]
    public void SummarizeError_ReturnsSafeDiagnosticMessage(Type exceptionType, string expected)
    {
        var method = typeof(ApiHealthHostedService).GetMethod(
            "SummarizeError", BindingFlags.NonPublic | BindingFlags.Static);
        method.Should().NotBeNull();

        var ex = (Exception)Activator.CreateInstance(exceptionType)!;
        var result = (string)method!.Invoke(null, new object[] { ex })!;

        result.Should().Be(expected);
    }

    [Fact]
    public void SummarizeError_DoesNotLeakExceptionMessageForGenericExceptions()
    {
        var method = typeof(ApiHealthHostedService).GetMethod(
            "SummarizeError", BindingFlags.NonPublic | BindingFlags.Static);

        var ex = new InvalidOperationException("secret-connection-string=foo;password=bar");
        var result = (string)method!.Invoke(null, new object[] { ex })!;

        result.Should().Be(nameof(InvalidOperationException));
        result.Should().NotContain("password");
        result.Should().NotContain("secret-connection-string");
    }

    [Fact]
    public void ApiHealthService_InMemoryOnlineOfflineState_StillWorks()
    {
        var service = new ApiHealthService();
        var envId = Guid.NewGuid();

        service.Record(envId, "Production", "http://localhost:5001/swagger", 200, 10, success: true);
        service.Get(envId)!.IsAvailable.Should().BeTrue();
        service.OnlineCount.Should().Be(1);

        service.Record(envId, "Production", "http://localhost:5001/swagger", 0, 10, success: false);
        service.Get(envId)!.IsAvailable.Should().BeFalse();
        service.Get(envId)!.ConsecutiveFailures.Should().Be(1);
        service.OfflineCount.Should().Be(1);
    }
}
