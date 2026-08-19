using System.Text.Json;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Interfaces;
using EnterpriseDeveloperPortal.Application.ResourceDiscovery.Models;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.ResourceDiscovery;

/// <summary>
/// Discovers resources from real infrastructure (SQL Server databases and Swagger/OpenAPI documents)
/// and upserts them into <c>cfg.Resources</c>.
/// <para>
/// Rules:
/// <list type="bullet">
///   <item>Resources are identified by the composite key (ProjectId, EnvironmentId, ResourceType, ResourceName).</item>
///   <item>Existing records are updated in-place — never duplicated.</item>
///   <item>Resources that disappeared from the source are marked <c>IsActive = false</c> — never hard-deleted.</item>
/// </list>
/// </para>
/// </summary>
public sealed class ResourceDiscoveryService : IResourceDiscoveryService
{
    private readonly IProjectEnvironmentRepository     _environments;
    private readonly IDatabaseConnectionFactory        _connectionFactory;
    private readonly ISchemaReader                     _schemaReader;
    private readonly ISwaggerReader                    _swaggerReader;
    private readonly ApplicationDbContext              _db;
    private readonly ILogger<ResourceDiscoveryService> _logger;

    public ResourceDiscoveryService(
        IProjectEnvironmentRepository      environments,
        IDatabaseConnectionFactory         connectionFactory,
        ISchemaReader                      schemaReader,
        ISwaggerReader                     swaggerReader,
        ApplicationDbContext               db,
        ILogger<ResourceDiscoveryService>  logger)
    {
        _environments      = environments;
        _connectionFactory = connectionFactory;
        _schemaReader      = schemaReader;
        _swaggerReader     = swaggerReader;
        _db                = db;
        _logger            = logger;
    }

    // ── Public interface ──────────────────────────────────────────────────────

    public async Task<SyncResult> SyncDatabaseResourcesAsync(
        Guid environmentId, CancellationToken cancellationToken = default)
    {
        var env = await _environments.GetByIdAsync(environmentId, cancellationToken);
        if (env is null)
            return Fail(environmentId, "Database", $"Environment {environmentId} not found.");

        var db = env.DatabaseConnection;
        if (db?.Server is null)
            return Fail(environmentId, "Database", "No database connection configured.", env.Name);

        _logger.LogInformation("ResourceDiscovery: syncing DB resources for environment {Id} ({Name}).",
                               environmentId, env.Name);
        try
        {
            await using var conn = await _connectionFactory.CreateAsync(environmentId, cancellationToken);
            if (conn is null)
                return Fail(environmentId, "Database", "Cannot build connection — check credentials.", env.Name);

            await conn.OpenAsync(cancellationToken);

            var tables = await _schemaReader.GetTablesAsync(conn.Connection, cancellationToken);
            var views  = await _schemaReader.GetViewsAsync(conn.Connection, cancellationToken);

            var discoveredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int added = 0, updated = 0;

            foreach (var t in tables)
            {
                var name = t.FullName; // [schema].[name]
                discoveredNames.Add($"{(int)ResourceType.Table}:{name}");
                var (a, u) = await UpsertAsync(env, ResourceType.Table, name, "Database", null, cancellationToken);
                added += a; updated += u;
            }

            foreach (var v in views)
            {
                var name = v.FullName;
                discoveredNames.Add($"{(int)ResourceType.View}:{name}");
                var (a, u) = await UpsertAsync(env, ResourceType.View, name, "Database", null, cancellationToken);
                added += a; updated += u;
            }

            var deactivated = await MarkInactiveAsync(env.Id, env.ProjectId,
                new[] { (int)ResourceType.Table, (int)ResourceType.View },
                discoveredNames, cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "ResourceDiscovery: DB sync complete for {Name} — +{Added} ~{Updated} -{Deactivated}.",
                env.Name, added, updated, deactivated);

            return new SyncResult
            {
                EnvironmentId   = environmentId,
                EnvironmentName = env.Name,
                Source          = "Database",
                Added           = added,
                Updated         = updated,
                Deactivated     = deactivated,
                Success         = true,
                SyncedAt        = DateTime.UtcNow,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ResourceDiscovery: DB sync failed for environment {Id}.", environmentId);
            return Fail(environmentId, "Database", ex.Message, env.Name);
        }
    }

    public async Task<SyncResult> SyncApiResourcesAsync(
        Guid environmentId, CancellationToken cancellationToken = default)
    {
        var env = await _environments.GetByIdAsync(environmentId, cancellationToken);
        if (env is null)
            return Fail(environmentId, "API", $"Environment {environmentId} not found.");

        var apiCfg = env.ApiConfiguration;
        if (string.IsNullOrEmpty(apiCfg?.SwaggerUrl))
            return Fail(environmentId, "API", "No Swagger URL configured.", env.Name);

        _logger.LogInformation("ResourceDiscovery: syncing API resources for environment {Id} ({Name}).",
                               environmentId, env.Name);
        try
        {
            var swagger = await _swaggerReader.ReadAsync(apiCfg.SwaggerUrl, cancellationToken);
            if (swagger is null)
                return Fail(environmentId, "API", $"Cannot read Swagger from {apiCfg.SwaggerUrl}.", env.Name);

            var discoveredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int added = 0, updated = 0;

            // Group by Path: a single Resources row per path represents the API resource,
            // regardless of how many HTTP methods (GET/POST/etc.) are exposed on it.
            // Without this grouping, each method would attempt its own insert for the
            // same (ProjectId, EnvironmentId, ResourceType, ResourceName) composite key
            // within the same unsaved change-tracker batch, causing a duplicate-key
            // violation on SaveChangesAsync.
            var operationsByPath = swagger.Operations
                .GroupBy(op => op.Path, StringComparer.OrdinalIgnoreCase);

            // Preload existing API resources for this environment once, to avoid N+1
            // queries and to guard against duplicate inserts within this same batch.
            var existingByName = await _db.Resources
                .IgnoreQueryFilters()
                .Where(r => r.ProjectId == env.ProjectId
                         && r.EnvironmentId == env.Id
                         && r.ResourceType == (int)ResourceType.API)
                .ToDictionaryAsync(r => r.ResourceName, StringComparer.OrdinalIgnoreCase, cancellationToken);

            foreach (var group in operationsByPath)
            {
                var name = group.Key; // unique per environment
                var ops  = group.ToList();
                discoveredNames.Add($"{(int)ResourceType.API}:{name}");

                var metadata = JsonSerializer.Serialize(new
                {
                    Methods    = ops.Select(op => op.Method).Distinct().OrderBy(m => m).ToList(),
                    Path       = name,
                    Version    = swagger.Version,
                    Operations = ops.Select(op => new
                    {
                        op.Method,
                        op.OperationId,
                        op.Summary,
                        Parameters = op.Parameters.Select(p => new
                        {
                            p.Name, p.In, p.Required, p.Type, p.Description,
                        }),
                    }),
                });

                var methodsSummary = string.Join(", ", ops.Select(op => op.Method).Distinct().OrderBy(m => m));
                var firstSummary   = ops.Select(op => op.Summary).FirstOrDefault(s => !string.IsNullOrEmpty(s));
                var description = string.IsNullOrEmpty(firstSummary)
                    ? $"{methodsSummary} {name}"
                    : $"{methodsSummary} {name} — {firstSummary}";

                var (a, u) = UpsertAsync(env, ResourceType.API, name, "API", metadata, existingByName, cancellationToken, description);
                added += a; updated += u;
            }

            var deactivated = await MarkInactiveAsync(env.Id, env.ProjectId,
                new[] { (int)ResourceType.API },
                discoveredNames, cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "ResourceDiscovery: API sync complete for {Name} — +{Added} ~{Updated} -{Deactivated}.",
                env.Name, added, updated, deactivated);

            return new SyncResult
            {
                EnvironmentId   = environmentId,
                EnvironmentName = env.Name,
                Source          = "API",
                Added           = added,
                Updated         = updated,
                Deactivated     = deactivated,
                Success         = true,
                SyncedAt        = DateTime.UtcNow,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ResourceDiscovery: API sync failed for environment {Id}.", environmentId);
            return Fail(environmentId, "API", ex.Message, env.Name);
        }
    }

    public async Task<IReadOnlyList<SyncResult>> SyncEnvironmentAsync(
        Guid environmentId, CancellationToken cancellationToken = default)
    {
        var results = new List<SyncResult>
        {
            await SyncDatabaseResourcesAsync(environmentId, cancellationToken),
            await SyncApiResourcesAsync(environmentId, cancellationToken),
        };
        return results.AsReadOnly();
    }

    public async Task<IReadOnlyList<SyncResult>> SyncProjectAsync(
        Guid projectId, CancellationToken cancellationToken = default)
    {
        var envs = await _environments.GetByProjectIdAsync(projectId, cancellationToken);
        var results = new List<SyncResult>();

        foreach (var env in envs.Where(e => e.IsActive))
        {
            var envResults = await SyncEnvironmentAsync(env.Id, cancellationToken);
            results.AddRange(envResults);
        }

        return results.AsReadOnly();
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<(int added, int updated)> UpsertAsync(
        Domain.Entities.ProjectEnvironment          env,
        ResourceType                                resourceType,
        string                                       resourceName,
        string                                       source,
        string?                                      metadata,
        CancellationToken                            ct,
        string?                                      description = null)
    {
        var existing = await _db.Resources
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r =>
                r.ProjectId     == env.ProjectId
             && r.EnvironmentId == env.Id
             && r.ResourceType  == (int)resourceType
             && r.ResourceName  == resourceName,
                ct);

        return UpsertCore(env, resourceType, resourceName, source, metadata, existing, description);
    }

    /// <summary>
    /// Upserts a resource using a preloaded lookup of existing resources for the current
    /// (ProjectId, EnvironmentId, ResourceType) scope, avoiding a per-item database round-trip
    /// and guaranteeing that resources added earlier in the same sync batch (but not yet saved)
    /// are recognized by subsequent lookups, preventing duplicate-key violations.
    /// </summary>
    private (int added, int updated) UpsertAsync(
        Domain.Entities.ProjectEnvironment          env,
        ResourceType                                resourceType,
        string                                       resourceName,
        string                                       source,
        string?                                      metadata,
        Dictionary<string, ResourceRecord>          existingByName,
        CancellationToken                           ct,
        string?                                      description = null)
    {
        existingByName.TryGetValue(resourceName, out var existing);
        var (added, updated) = UpsertCore(env, resourceType, resourceName, source, metadata, existing, description);

        if (added > 0)
        {
            // Track the newly created record so later iterations in this batch see it too.
            var created = _db.ChangeTracker.Entries<ResourceRecord>()
                .Select(e => e.Entity)
                .First(r => r.ProjectId == env.ProjectId
                         && r.EnvironmentId == env.Id
                         && r.ResourceType == (int)resourceType
                         && r.ResourceName == resourceName);
            existingByName[resourceName] = created;
        }

        return (added, updated);
    }

    private (int added, int updated) UpsertCore(
        Domain.Entities.ProjectEnvironment env,
        ResourceType                       resourceType,
        string                             resourceName,
        string                             source,
        string?                            metadata,
        ResourceRecord?                    existing,
        string?                            description)
    {
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            _db.Resources.Add(new ResourceRecord
            {
                Id            = Guid.NewGuid(),
                ProjectId     = env.ProjectId,
                EnvironmentId = env.Id,
                ResourceType  = (int)resourceType,
                ResourceName  = resourceName,
                Description   = description,
                Source        = source,
                IsActive      = true,
                LastSyncedAt  = now,
                Metadata      = metadata,
            });
            return (1, 0);
        }

        existing.IsActive     = true;
        existing.LastSyncedAt = now;
        existing.Source       = source;
        existing.Metadata     = metadata;
        if (description is not null) existing.Description = description;
        existing.IsDeleted    = false; // un-delete if previously soft-deleted

        return (0, 1);
    }

    private async Task<int> MarkInactiveAsync(
        Guid              environmentId,
        Guid              projectId,
        int[]             resourceTypes,
        HashSet<string>   activeCompositeKeys,
        CancellationToken ct)
    {
        var existing = await _db.Resources
            .IgnoreQueryFilters()
            .Where(r => r.EnvironmentId == environmentId
                     && r.ProjectId     == projectId
                     && resourceTypes.Contains(r.ResourceType)
                     && r.IsActive)
            .ToListAsync(ct);

        int deactivated = 0;
        foreach (var r in existing)
        {
            var key = $"{r.ResourceType}:{r.ResourceName}";
            if (!activeCompositeKeys.Contains(key))
            {
                r.IsActive = false;
                deactivated++;
            }
        }
        return deactivated;
    }

    private static SyncResult Fail(Guid environmentId, string source, string error, string envName = "")
        => new()
        {
            EnvironmentId   = environmentId,
            EnvironmentName = envName,
            Source          = source,
            Success         = false,
            Error           = error,
            SyncedAt        = DateTime.UtcNow,
        };
}
