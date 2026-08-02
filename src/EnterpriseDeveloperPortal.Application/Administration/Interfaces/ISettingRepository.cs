using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Administration.Interfaces;

/// <summary>
/// Repository contract for <see cref="Setting"/> persistence operations.
/// Provides both tracked (command path) and untracked (query path) lookup methods
/// to avoid unnecessary change-tracker overhead in read-only scenarios.
/// </summary>
public interface ISettingRepository
{
    /// <summary>
    /// Retrieves a <b>tracked</b> <see cref="Setting"/> by its ID.
    /// Use this in command handlers that will subsequently call <c>UpdateAsync</c> or <c>RemoveAsync</c>.
    /// </summary>
    /// <param name="id">The setting's primary key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Setting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an <b>untracked</b> <see cref="Setting"/> by its ID.
    /// Use this in query handlers where the entity will not be modified.
    /// </summary>
    /// <param name="id">The setting's primary key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Setting?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an untracked <see cref="Setting"/> by its unique key string.
    /// </summary>
    /// <param name="key">The setting key (e.g. <c>"SmtpHost"</c> or <c>"FeatureFlag:NewDashboard"</c>).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Setting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted settings as an unordered list.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<Setting>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Stages a new setting for insertion.</summary>
    Task AddAsync(Setting setting, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing setting.</summary>
    Task UpdateAsync(Setting setting, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an existing setting.</summary>
    Task RemoveAsync(Setting setting, CancellationToken cancellationToken = default);
}
