using System.Collections.Concurrent;
using EnterpriseDeveloperPortal.Application.Notifications;

namespace EnterpriseDeveloperPortal.Infrastructure.Notifications;

/// <summary>
/// Ring-buffer notification store (singleton).
/// Keeps at most <see cref="MaxCapacity"/> notifications; oldest are dropped when capacity is reached.
/// </summary>
public sealed class InMemoryNotificationService : INotificationService
{
    private const int MaxCapacity = 100;

    private readonly ConcurrentQueue<NotificationRecord>    _buffer = new();
    private readonly ConcurrentDictionary<Guid, bool>       _readFlags = new();
    private readonly object                                  _trim = new();

    public IReadOnlyList<NotificationRecord> GetRecent(int maxCount = 20)
        => _buffer.Reverse().Take(maxCount).ToList().AsReadOnly();

    public IReadOnlyList<NotificationRecord> GetUnread()
        => _buffer.Where(n => !n.IsRead).Reverse().ToList().AsReadOnly();

    public int UnreadCount => _buffer.Count(n => !n.IsRead);

    public void Push(NotificationType type, string title, string message,
                     NotificationSeverity severity = NotificationSeverity.Info)
    {
        var record = new NotificationRecord
        {
            Type     = type,
            Severity = severity,
            Title    = title,
            Message  = message,
        };

        _buffer.Enqueue(record);

        // Trim when over capacity (best-effort — non-critical race is acceptable)
        if (_buffer.Count > MaxCapacity)
        {
            lock (_trim)
            {
                while (_buffer.Count > MaxCapacity)
                    _buffer.TryDequeue(out _);
            }
        }
    }

    public void MarkRead(Guid id)
    {
        foreach (var n in _buffer.Where(n => n.Id == id))
            n.IsRead = true;
    }

    public void MarkAllRead()
    {
        foreach (var n in _buffer)
            n.IsRead = true;
    }
}
