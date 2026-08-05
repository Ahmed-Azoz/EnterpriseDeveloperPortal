using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Models;

namespace EnterpriseDeveloperPortal.Application.ResourceDiscovery.Interfaces;

/// <summary>
/// Discovers and synchronizes resources (database tables/views and API endpoints)
/// from project environment sources into the <c>cfg.Resources</c> catalogue.
/// <para>
/// Resources are never manually created by administrators — they are always
/// sourced from real infrastructure and kept in sync automatically.
/// </para>
/// </summary>
public interface IResourceDiscoveryService
{
    /// <summary>
    /// Discovers all tables and views from the environment's configured database
    /// and upserts them into <c>cfg.Resources</c>.
    /// Resources that were previously discovered but are no longer present are
    /// marked <c>IsActive = false</c> (never hard-deleted).
    /// </summary>
    Task<SyncResult> SyncDatabaseResourcesAsync(
        Guid              environmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the environment's Swagger/OpenAPI document and upserts all GET endpoints
    /// into <c>cfg.Resources</c> as API resources.
    /// Resources that no longer appear in the Swagger are marked inactive.
    /// </summary>
    Task<SyncResult> SyncApiResourcesAsync(
        Guid              environmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs both <see cref="SyncDatabaseResourcesAsync"/> and <see cref="SyncApiResourcesAsync"/>
    /// for the specified environment and returns aggregated results.
    /// </summary>
    Task<IReadOnlyList<SyncResult>> SyncEnvironmentAsync(
        Guid              environmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Syncs all active environments for the specified project.
    /// </summary>
    Task<IReadOnlyList<SyncResult>> SyncProjectAsync(
        Guid              projectId,
        CancellationToken cancellationToken = default);
}
