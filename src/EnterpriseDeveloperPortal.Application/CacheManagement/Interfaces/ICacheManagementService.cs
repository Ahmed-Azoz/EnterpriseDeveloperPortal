using EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;

namespace EnterpriseDeveloperPortal.Application.CacheManagement.Interfaces;

/// <summary>
/// Service that exposes administrative operations over the application's in-memory cache.
/// Allows the administration UI to inspect cache statistics, clear all entries, and compact
/// the cache under memory pressure.
/// </summary>
public interface ICacheManagementService
{
    /// <summary>Returns current cache statistics (entry count, memory usage, hit/miss rates).</summary>
    CacheStatsDto GetStats();

    /// <summary>Removes all entries from the cache immediately.</summary>
    void Clear();

    /// <summary>
    /// Removes the least-recently-used fraction of entries from the cache.
    /// </summary>
    /// <param name="fraction">
    /// The proportion of entries to remove, expressed as a value between 0 and 1
    /// (e.g. <c>0.25</c> removes 25% of entries).
    /// </param>
    void Compact(double fraction);
}
