namespace EnterpriseDeveloperPortal.Application.ResourceDiscovery.Models;

/// <summary>
/// The outcome of a single resource-discovery synchronization run.
/// </summary>
public sealed class SyncResult
{
    public Guid      EnvironmentId   { get; init; }
    public string    EnvironmentName { get; init; } = string.Empty;

    /// <summary>"Database" or "API".</summary>
    public string    Source          { get; init; } = string.Empty;

    public int       Added           { get; init; }
    public int       Updated         { get; init; }
    public int       Deactivated     { get; init; }
    public bool      Success         { get; init; }
    public string?   Error           { get; init; }
    public DateTime  SyncedAt        { get; init; } = DateTime.UtcNow;
}
