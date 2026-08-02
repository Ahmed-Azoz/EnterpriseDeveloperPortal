using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Administration.Interfaces;

public interface ISettingRepository
{
    /// <summary>Tracked lookup for command (write) paths; benefits from EF identity-map caching.</summary>
    Task<Setting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Untracked lookup for read-only query paths; avoids change-tracker overhead.</summary>
    Task<Setting?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Setting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Setting>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Setting setting, CancellationToken cancellationToken = default);
    Task UpdateAsync(Setting setting, CancellationToken cancellationToken = default);
    Task RemoveAsync(Setting setting, CancellationToken cancellationToken = default);
}
