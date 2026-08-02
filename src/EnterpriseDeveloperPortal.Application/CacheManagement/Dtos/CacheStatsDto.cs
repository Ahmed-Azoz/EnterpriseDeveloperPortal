namespace EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;

/// <summary>
/// Data-transfer object that describes the current state of the application's in-memory cache.
/// Returned by <see cref="Interfaces.ICacheManagementService.GetStats"/>.
/// </summary>
public class CacheStatsDto
{
    /// <summary>Gets or sets the number of entries currently held in the cache.</summary>
    public long      EntryCount    { get; set; }

    /// <summary>Gets or sets the UTC date and time at which the cache was last cleared, or <see langword="null"/> if it has never been cleared.</summary>
    public DateTime? LastClearedAt { get; set; }

    /// <summary>Gets or sets a human-readable status label (e.g. <c>"Active"</c>).</summary>
    public string    Status        { get; set; } = "Active";
}
