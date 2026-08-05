using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Notifications;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// JSON API for the in-browser notification center.
/// The topbar bell icon polls <see cref="GetUnread"/> and <see cref="GetCount"/>
/// to drive the badge and dropdown.
/// </summary>
[Authorize]
[Route("api/notifications")]
[ApiController]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    /// <summary>Returns the most recent 20 notifications (read and unread).</summary>
    [HttpGet]
    public IActionResult GetRecent()
    {
        var items = _notifications.GetRecent(20);
        return Ok(items.Select(n => new
        {
            id       = n.Id,
            type     = n.Type.ToString(),
            severity = n.Severity.ToString(),
            title    = n.Title,
            message  = n.Message,
            isRead   = n.IsRead,
            ago      = TimeAgo(n.Timestamp),
        }));
    }

    /// <summary>Returns the unread notification count only (for badge polling).</summary>
    [HttpGet("count")]
    public IActionResult GetCount() => Ok(new { count = _notifications.UnreadCount });

    /// <summary>Marks a single notification as read.</summary>
    [HttpPost("{id:guid}/read")]
    public IActionResult MarkRead(Guid id)
    {
        _notifications.MarkRead(id);
        return Ok();
    }

    /// <summary>Marks all notifications as read.</summary>
    [HttpPost("read-all")]
    public IActionResult MarkAllRead()
    {
        _notifications.MarkAllRead();
        return Ok(new { count = 0 });
    }

    private static string TimeAgo(DateTime utc)
    {
        var diff = DateTime.UtcNow - utc;
        if (diff.TotalSeconds < 60)  return "just now";
        if (diff.TotalMinutes < 60)  return $"{(int)diff.TotalMinutes}m ago";
        if (diff.TotalHours   < 24)  return $"{(int)diff.TotalHours}h ago";
        return $"{(int)diff.TotalDays}d ago";
    }
}
