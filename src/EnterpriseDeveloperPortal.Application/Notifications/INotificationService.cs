namespace EnterpriseDeveloperPortal.Application.Notifications;

/// <summary>
/// In-memory notification center.  Holds the most recent notifications in a ring buffer.
/// Implementations are singletons; notifications are not persisted across restarts.
/// </summary>
public interface INotificationService
{
    /// <summary>Returns the most recent notifications, newest first.</summary>
    IReadOnlyList<NotificationRecord> GetRecent(int maxCount = 20);

    /// <summary>Returns unread notifications only.</summary>
    IReadOnlyList<NotificationRecord> GetUnread();

    /// <summary>Total number of unread notifications.</summary>
    int UnreadCount { get; }

    /// <summary>Pushes a new notification into the buffer.</summary>
    void Push(NotificationType type, string title, string message, NotificationSeverity severity = NotificationSeverity.Info);

    /// <summary>Marks a notification as read.</summary>
    void MarkRead(Guid id);

    /// <summary>Marks all notifications as read.</summary>
    void MarkAllRead();
}

public enum NotificationType
{
    ConnectionFailure,
    SwaggerSyncFailure,
    UnauthorizedAccess,
    ApiFailure,
    BackgroundJobFailure,
    LongRunningQuery,
    Info,
}

public enum NotificationSeverity { Info, Warning, Error }

public sealed class NotificationRecord
{
    public Guid                 Id        { get; init; } = Guid.NewGuid();
    public NotificationType     Type      { get; init; }
    public NotificationSeverity Severity  { get; init; }
    public string               Title     { get; init; } = string.Empty;
    public string               Message   { get; init; } = string.Empty;
    public DateTime             Timestamp { get; init; } = DateTime.UtcNow;
    public bool                 IsRead    { get; set; }
}
