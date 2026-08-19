using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PE = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class ProjectEnvironmentRepository : IProjectEnvironmentRepository
{
    private readonly ApplicationDbContext _ctx;

    public ProjectEnvironmentRepository(ApplicationDbContext ctx) => _ctx = ctx;

    // ── Queries ───────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ProjectEnvironment>> GetByProjectIdAsync(
        Guid projectId, CancellationToken cancellationToken = default)
    {
        var rows = await _ctx.ProjectEnvironments
            .AsNoTracking()
            .Include(e => e.DatabaseConnection)
            .Include(e => e.ApiConfiguration)
            .Include(e => e.Features)
            .Where(e => e.ProjectId == projectId && !e.IsDeleted)
            .OrderBy(e => e.EnvironmentType)
            .ToListAsync(cancellationToken);

        return rows.Select(MapToDomain).ToList().AsReadOnly();
    }

    public async Task<ProjectEnvironment?> GetByIdAsync(
        Guid environmentId, CancellationToken cancellationToken = default)
    {
        var row = await _ctx.ProjectEnvironments
            .AsNoTracking()
            .Include(e => e.DatabaseConnection)
            .Include(e => e.ApiConfiguration)
            .Include(e => e.Features)
            .FirstOrDefaultAsync(e => e.Id == environmentId && !e.IsDeleted, cancellationToken);

        return row is null ? null : MapToDomain(row);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public async Task AddRangeAsync(
        IEnumerable<ProjectEnvironment> environments,
        CancellationToken cancellationToken = default)
    {
        foreach (var d in environments)
            await _ctx.ProjectEnvironments.AddAsync(MapToPersistence(d), cancellationToken);
    }

    public async Task SaveDatabaseConnectionAsync(
        ProjectDatabaseConnection connection,
        CancellationToken cancellationToken = default)
    {
        var existing = await _ctx.ProjectDatabaseConnections
            .FirstOrDefaultAsync(x => x.EnvironmentId == connection.EnvironmentId, cancellationToken);

        if (existing is null)
        {
            await _ctx.ProjectDatabaseConnections.AddAsync(MapDbConnectionToPersistence(connection), cancellationToken);
        }
        else
        {
            existing.DatabaseProvider       = connection.DatabaseProvider;
            existing.Server                 = connection.Server;
            existing.DatabaseName           = connection.DatabaseName;
            existing.AuthenticationType     = connection.AuthenticationType;
            existing.Username               = connection.Username;
            existing.EncryptedPassword      = connection.EncryptedPassword;
            existing.EncryptConnection      = connection.EncryptConnection;
            existing.TrustServerCertificate = connection.TrustServerCertificate;
            existing.ConnectionTimeout      = connection.ConnectionTimeout;
            _ctx.ProjectDatabaseConnections.Update(existing);
        }
    }

    public async Task SaveApiConfigurationAsync(
        ProjectApiConfiguration config,
        CancellationToken cancellationToken = default)
    {
        var existing = await _ctx.ProjectApiConfigurations
            .FirstOrDefaultAsync(x => x.EnvironmentId == config.EnvironmentId, cancellationToken);

        if (existing is null)
        {
            await _ctx.ProjectApiConfigurations.AddAsync(MapApiConfigToPersistence(config), cancellationToken);
        }
        else
        {
            existing.SwaggerUrl             = config.SwaggerUrl;
            existing.TokenApiUrl            = config.TokenApiUrl;
            existing.AuthenticationType     = config.AuthenticationType;
            existing.ClientId               = config.ClientId;
            existing.EncryptedClientSecret  = config.EncryptedClientSecret;
            existing.EncryptedBearerToken   = config.EncryptedBearerToken;
            existing.BasicUsername          = config.BasicUsername;
            existing.EncryptedBasicPassword = config.EncryptedBasicPassword;
            existing.ApiKeyHeaderName       = config.ApiKeyHeaderName;
            existing.EncryptedApiKey        = config.EncryptedApiKey;
            existing.ApiVersion             = config.ApiVersion;
            existing.TimeoutSeconds         = config.TimeoutSeconds;
            _ctx.ProjectApiConfigurations.Update(existing);
        }
    }

    public async Task SaveFeaturesAsync(
        ProjectFeature features,
        CancellationToken cancellationToken = default)
    {
        var existing = await _ctx.ProjectFeatures
            .FirstOrDefaultAsync(x => x.EnvironmentId == features.EnvironmentId, cancellationToken);

        if (existing is null)
        {
            await _ctx.ProjectFeatures.AddAsync(MapFeatureToPersistence(features), cancellationToken);
        }
        else
        {
            existing.SqlExplorerEnabled = features.SqlExplorerEnabled;
            existing.ApiExplorerEnabled = features.ApiExplorerEnabled;
            existing.UpdateEnabled      = features.UpdateEnabled;
            existing.DeleteEnabled      = features.DeleteEnabled;
            existing.AuditEnabled       = features.AuditEnabled;
            existing.ExportEnabled      = features.ExportEnabled;
            _ctx.ProjectFeatures.Update(existing);
        }
    }

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static ProjectEnvironment MapToDomain(PE.ProjectEnvironment e) => new()
    {
        Id              = e.Id,
        ProjectId       = e.ProjectId,
        EnvironmentType = e.EnvironmentType,
        Name            = e.Name,
        IsActive        = e.IsActive,
        DatabaseConnection = e.DatabaseConnection is null ? null : new ProjectDatabaseConnection
        {
            EnvironmentId          = e.DatabaseConnection.EnvironmentId,
            DatabaseProvider       = e.DatabaseConnection.DatabaseProvider,
            Server                 = e.DatabaseConnection.Server,
            DatabaseName           = e.DatabaseConnection.DatabaseName,
            AuthenticationType     = e.DatabaseConnection.AuthenticationType,
            Username               = e.DatabaseConnection.Username,
            EncryptedPassword      = e.DatabaseConnection.EncryptedPassword,
            EncryptConnection      = e.DatabaseConnection.EncryptConnection,
            TrustServerCertificate = e.DatabaseConnection.TrustServerCertificate,
            ConnectionTimeout      = e.DatabaseConnection.ConnectionTimeout,
        },
        ApiConfiguration = e.ApiConfiguration is null ? null : new ProjectApiConfiguration
        {
            EnvironmentId         = e.ApiConfiguration.EnvironmentId,
            SwaggerUrl            = e.ApiConfiguration.SwaggerUrl,
            TokenApiUrl           = e.ApiConfiguration.TokenApiUrl,
            AuthenticationType    = e.ApiConfiguration.AuthenticationType,
            ClientId              = e.ApiConfiguration.ClientId,
            EncryptedClientSecret = e.ApiConfiguration.EncryptedClientSecret,
            EncryptedBearerToken   = e.ApiConfiguration.EncryptedBearerToken,
            BasicUsername          = e.ApiConfiguration.BasicUsername,
            EncryptedBasicPassword = e.ApiConfiguration.EncryptedBasicPassword,
            ApiKeyHeaderName       = e.ApiConfiguration.ApiKeyHeaderName,
            EncryptedApiKey        = e.ApiConfiguration.EncryptedApiKey,
            ApiVersion            = e.ApiConfiguration.ApiVersion,
            TimeoutSeconds        = e.ApiConfiguration.TimeoutSeconds,
        },
        Features = e.Features is null ? null : new ProjectFeature
        {
            EnvironmentId      = e.Features.EnvironmentId,
            SqlExplorerEnabled = e.Features.SqlExplorerEnabled,
            ApiExplorerEnabled = e.Features.ApiExplorerEnabled,
            UpdateEnabled      = e.Features.UpdateEnabled,
            DeleteEnabled      = e.Features.DeleteEnabled,
            AuditEnabled       = e.Features.AuditEnabled,
            ExportEnabled      = e.Features.ExportEnabled,
        },
    };

    private static PE.ProjectEnvironment MapToPersistence(ProjectEnvironment d) => new()
    {
        Id              = d.Id == default ? Guid.NewGuid() : d.Id,
        ProjectId       = d.ProjectId,
        EnvironmentType = d.EnvironmentType,
        Name            = d.Name,
        IsActive        = d.IsActive,
        DatabaseConnection = d.DatabaseConnection is null ? null
            : MapDbConnectionToPersistence(d.DatabaseConnection),
        ApiConfiguration = d.ApiConfiguration is null ? null
            : MapApiConfigToPersistence(d.ApiConfiguration),
        Features = d.Features is null ? null
            : MapFeatureToPersistence(d.Features),
    };

    private static PE.ProjectDatabaseConnection MapDbConnectionToPersistence(
        ProjectDatabaseConnection d) => new()
    {
        EnvironmentId          = d.EnvironmentId,
        DatabaseProvider       = d.DatabaseProvider,
        Server                 = d.Server,
        DatabaseName           = d.DatabaseName,
        AuthenticationType     = d.AuthenticationType,
        Username               = d.Username,
        EncryptedPassword      = d.EncryptedPassword,
        EncryptConnection      = d.EncryptConnection,
        TrustServerCertificate = d.TrustServerCertificate,
        ConnectionTimeout      = d.ConnectionTimeout,
    };

    private static PE.ProjectApiConfiguration MapApiConfigToPersistence(
        ProjectApiConfiguration d) => new()
    {
        EnvironmentId          = d.EnvironmentId,
        SwaggerUrl             = d.SwaggerUrl,
        TokenApiUrl            = d.TokenApiUrl,
        AuthenticationType     = d.AuthenticationType,
        ClientId               = d.ClientId,
        EncryptedClientSecret  = d.EncryptedClientSecret,
        EncryptedBearerToken   = d.EncryptedBearerToken,
        BasicUsername          = d.BasicUsername,
        EncryptedBasicPassword = d.EncryptedBasicPassword,
        ApiKeyHeaderName       = d.ApiKeyHeaderName,
        EncryptedApiKey        = d.EncryptedApiKey,
        ApiVersion             = d.ApiVersion,
        TimeoutSeconds         = d.TimeoutSeconds,
    };

    private static PE.ProjectFeature MapFeatureToPersistence(ProjectFeature d) => new()
    {
        EnvironmentId      = d.EnvironmentId,
        SqlExplorerEnabled = d.SqlExplorerEnabled,
        ApiExplorerEnabled = d.ApiExplorerEnabled,
        UpdateEnabled      = d.UpdateEnabled,
        DeleteEnabled      = d.DeleteEnabled,
        AuditEnabled       = d.AuditEnabled,
        ExportEnabled      = d.ExportEnabled,
    };
}
