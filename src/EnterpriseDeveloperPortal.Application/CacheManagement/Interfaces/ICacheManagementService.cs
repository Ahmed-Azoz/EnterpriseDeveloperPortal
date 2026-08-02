using EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;

namespace EnterpriseDeveloperPortal.Application.CacheManagement.Interfaces;

public interface ICacheManagementService
{
    CacheStatsDto GetStats();
    void Clear();
    void Compact(double fraction);
}
