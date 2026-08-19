using EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;
using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.BackgroundJobs;

public class PeriodicHostedServiceBaseCancellationTests
{
    /// <summary>No-op job service used to observe status/execution calls without persistence.</summary>
    private sealed class FakeBackgroundJobService : IBackgroundJobService
    {
        public IReadOnlyList<BackgroundJobDto> GetAll() => Array.Empty<BackgroundJobDto>();
        public void RecordExecution(string jobId, bool success, long durationMs, string result) { }
        public void SetStatus(string jobId, string status) { }
    }

    private sealed class FakeNotificationService : INotificationService
    {
        public IReadOnlyList<NotificationRecord> GetRecent(int maxCount = 20) => Array.Empty<NotificationRecord>();
        public IReadOnlyList<NotificationRecord> GetUnread() => Array.Empty<NotificationRecord>();
        public int UnreadCount => 0;
        public void Push(NotificationType type, string title, string message, NotificationSeverity severity = NotificationSeverity.Info) { }
        public void MarkRead(Guid id) { }
        public void MarkAllRead() { }
    }

    /// <summary>
    /// Test double for the periodic hosted service base. Exposes a long InitialDelay (which
    /// is what previously caused an unhandled TaskCanceledException when the host stopped
    /// during the initial startup delay) while allowing the test to cancel immediately.
    /// The iteration body increments a counter so the test can assert it never runs when
    /// cancellation happens during the initial delay.
    /// </summary>
    private sealed class TestPeriodicHostedService : PeriodicHostedServiceBase
    {
        public int IterationCount;

        public TestPeriodicHostedService(IServiceScopeFactory scopeFactory)
            : base(scopeFactory, new FakeBackgroundJobService(), new FakeNotificationService(), NullLogger.Instance)
        {
        }

        // Same 15-second value used in production; cancellation is triggered well before this elapses.
        protected override TimeSpan InitialDelay => TimeSpan.FromSeconds(15);

        protected override string JobId => "test-job";

        protected override TimeSpan Interval => TimeSpan.FromSeconds(15);

        protected override Task ExecuteIterationAsync(IServiceScope scope, CancellationToken ct)
        {
            Interlocked.Increment(ref IterationCount);
            return Task.CompletedTask;
        }

        public Task InvokeExecuteAsync(CancellationToken stoppingToken) => ExecuteAsyncPublic(stoppingToken);

        // BackgroundService.ExecuteAsync is protected; expose it for the test via a public wrapper.
        private Task ExecuteAsyncPublic(CancellationToken stoppingToken)
        {
            var method = typeof(PeriodicHostedServiceBase).GetMethod(
                "ExecuteAsync",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            return (Task)method.Invoke(this, new object[] { stoppingToken })!;
        }
    }

    [Fact]
    public async Task ExecuteAsync_CancelledDuringInitialDelay_ExitsGracefully_WithoutRunningIterationOrThrowing()
    {
        var services = new ServiceCollection();
        await using var provider = services.BuildServiceProvider();

        var service = new TestPeriodicHostedService(provider.GetRequiredService<IServiceScopeFactory>());

        using var cts = new CancellationTokenSource();
        cts.Cancel(); // Simulate host shutdown occurring during the initial startup delay.

        Func<Task> act = () => service.InvokeExecuteAsync(cts.Token);

        await act.Should().NotThrowAsync();
        service.IterationCount.Should().Be(0, "the periodic job body must not execute after cancellation during the initial delay");
    }
}
