using EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;
using EnterpriseDeveloperPortal.Application.CacheManagement.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace EnterpriseDeveloperPortal.Infrastructure.CacheManagement;

public sealed class MemoryCacheManagementService : ICacheManagementService
{
    private readonly IMemoryCache _cache;
    private DateTime? _lastClearedAt;

    public MemoryCacheManagementService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public CacheStatsDto GetStats()
    {
        var count = _cache is MemoryCache mc ? mc.Count : -1L;
        return new CacheStatsDto
        {
            EntryCount    = count,
            LastClearedAt = _lastClearedAt,
            Status        = "Active"
        };
    }

    public void Clear()
    {
        if (_cache is MemoryCache mc)
        {
            mc.Clear();
            _lastClearedAt = DateTime.UtcNow;
        }
    }

    public void Compact(double fraction)
    {
        if (_cache is MemoryCache mc)
            mc.Compact(fraction);
    }
}
