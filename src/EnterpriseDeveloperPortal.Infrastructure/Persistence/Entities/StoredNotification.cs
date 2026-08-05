namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for a portal notification.
/// Maps to <see cref="EnterpriseDeveloperPortal.Application.Notifications.NotificationRecord"/>.
/// Named <c>StoredNotification</c> to avoid a namespace conflict with the Application-layer POCO.
/// </summary>
public sealed class StoredNotification
{
    public Guid     Id        { get; set; }
    public string   Type      { get; set; } = string.Empty;
    public string   Severity  { get; set; } = string.Empty;
    public string   Title     { get; set; } = string.Empty;
    public string   Message   { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool     IsRead    { get; set; }
}
