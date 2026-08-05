using EnterpriseDeveloperPortal.Application.Notifications;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Notifications;

/// <summary>
/// Database-backed notification service.
/// Registered as a singleton — uses <see cref="IServiceScopeFactory"/> to create a fresh
/// EF Core scope for every read/write operation (EF DbContext is scoped, not thread-safe).
/// <para>
/// The existing <c>GET /api/notifications</c> and polling endpoints continue to work
/// without any controller or UI changes.
/// </para>
/// </summary>
public sealed class DbNotificationService : INotificationService
{
    private readonly IServiceScopeFactory          _scopeFactory;
    private readonly ILogger<DbNotificationService> _logger;

    public DbNotificationService(
        IServiceScopeFactory           scopeFactory,
        ILogger<DbNotificationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    // ── INotificationService ──────────────────────────────────────────────────

    public IReadOnlyList<NotificationRecord> GetRecent(int maxCount = 20)
        => RunSync(async db => await db.Notifications
            .AsNoTracking()
            .OrderByDescending(n => n.Timestamp)
            .Take(maxCount)
            .Select(n => Map(n))
            .ToListAsync());

    public IReadOnlyList<NotificationRecord> GetUnread()
        => RunSync(async db => await db.Notifications
            .AsNoTracking()
            .Where(n => !n.IsRead)
            .OrderByDescending(n => n.Timestamp)
            .Select(n => Map(n))
            .ToListAsync());

    public int UnreadCount
        => RunSync(async db => await db.Notifications.CountAsync(n => !n.IsRead));

    public void Push(NotificationType type, string title, string message,
                     NotificationSeverity severity = NotificationSeverity.Info)
    {
        var entity = new StoredNotification
        {
            Id        = Guid.NewGuid(),
            Type      = type.ToString(),
            Severity  = severity.ToString(),
            Title     = title,
            Message   = message,
            Timestamp = DateTime.UtcNow,
            IsRead    = false,
        };

        RunSync(async db =>
        {
            db.Notifications.Add(entity);
            await db.SaveChangesAsync();
            return 0;
        });
    }

    public void MarkRead(Guid id)
    {
        RunSync(async db =>
        {
            var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id);
            if (n is not null) { n.IsRead = true; await db.SaveChangesAsync(); }
            return 0;
        });
    }

    public void MarkAllRead()
    {
        RunSync(async db =>
        {
            await db.Notifications
                .Where(n => !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
            return 0;
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Runs an async DB operation synchronously using a short-lived scope.
    /// Acceptable here because <see cref="INotificationService"/> has synchronous members
    /// (GetRecent, UnreadCount, Push, MarkRead, MarkAllRead) that cannot be async in the
    /// interface without a breaking change to all callers, including Razor views and the
    /// hosted-service base class.
    /// </summary>
    private T RunSync<T>(Func<ApplicationDbContext, Task<T>> work)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return work(db).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DbNotificationService: database operation failed.");
            // Return safe defaults so the notification ring never crashes the caller
            if (typeof(T) == typeof(int))           return (T)(object)0;
            if (typeof(T) == typeof(List<NotificationRecord>)) return (T)(object)new List<NotificationRecord>();
            return default!;
        }
    }

    private static NotificationRecord Map(StoredNotification n) => new()
    {
        Id        = n.Id,
        Type      = Enum.TryParse<NotificationType>(n.Type, out var t) ? t : NotificationType.Info,
        Severity  = Enum.TryParse<NotificationSeverity>(n.Severity, out var s) ? s : NotificationSeverity.Info,
        Title     = n.Title,
        Message   = n.Message,
        Timestamp = n.Timestamp,
        IsRead    = n.IsRead,
    };
}
