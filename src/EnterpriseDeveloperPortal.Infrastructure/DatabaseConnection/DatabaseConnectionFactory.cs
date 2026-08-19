using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using AppModels = EnterpriseDeveloperPortal.Application.Common.Models;

namespace EnterpriseDeveloperPortal.Infrastructure.DatabaseConnection;

/// <summary>
/// The single authorised factory for creating connections to external project databases.
/// <para>
/// All SQL Explorer features and any other service that targets a project database
/// MUST obtain their <see cref="SqlConnection"/> through this factory.
/// Credentials are decrypted via <see cref="IEncryptionService"/> at call time
/// — the plaintext password is never stored beyond the scope of this method.
/// </para>
/// </summary>
public sealed class DatabaseConnectionFactory : IDatabaseConnectionFactory
{
    private readonly IProjectEnvironmentRepository     _environments;
    private readonly IEncryptionService                _encryption;
    private readonly ILogger<DatabaseConnectionFactory> _logger;

    public DatabaseConnectionFactory(
        IProjectEnvironmentRepository      environments,
        IEncryptionService                 encryption,
        ILogger<DatabaseConnectionFactory> logger)
    {
        _environments = environments;
        _encryption   = encryption;
        _logger       = logger;
    }

    /// <inheritdoc />
    public async Task<AppModels.DatabaseConnection?> CreateAsync(
        Guid              environmentId,
        CancellationToken cancellationToken = default)
    {
        var env = await _environments.GetByIdAsync(environmentId, cancellationToken);
        var db  = env?.DatabaseConnection;

        if (db?.Server is null || db.DatabaseName is null)
        {
            _logger.LogWarning(
                "DatabaseConnectionFactory: environment {Id} has no database connection configured.",
                environmentId);
            return null;
        }

        // Decrypt credentials — plaintext password lives only in this stack frame
        var plainPassword = _encryption.TryDecrypt(db.EncryptedPassword);

        var csb = new SqlConnectionStringBuilder
        {
            DataSource             = db.Server,
            InitialCatalog         = db.DatabaseName,
            ConnectTimeout         = db.ConnectionTimeout > 0 ? db.ConnectionTimeout : 30,
            TrustServerCertificate = db.TrustServerCertificate,
        };

        if (db.AuthenticationType == "Windows")
        {
            csb.IntegratedSecurity = true;
        }
        else
        {
            csb.UserID   = db.Username ?? string.Empty;
            csb.Password = plainPassword ?? string.Empty;
        }

        // Modern Microsoft.Data.SqlClient defaults Encrypt to Mandatory even when not set
        // explicitly, which fails against local/dev SQL Server instances presenting untrusted
        // self-signed certificates. Mirror TestDatabaseConnection's explicit Encrypt assignment
        // so behavior between "Test Connection" and real discovery/query connections is consistent.
        csb.Encrypt = db.EncryptConnection
            ? SqlConnectionEncryptOption.Mandatory
            : SqlConnectionEncryptOption.Optional;

        // Build a human-readable connection name for audit entries
        var projectName     = env!.ProjectId.ToString("D")[..8];   // first 8 chars of project GUID
        var environmentName = env.Name;
        var connectionName  = $"{projectName}.{environmentName}";

        _logger.LogDebug(
            "DatabaseConnectionFactory: creating connection '{Name}' for environment {Id}.",
            connectionName, environmentId);

        var sqlConnection = new SqlConnection(csb.ConnectionString);

        return new AppModels.DatabaseConnection(
            connection:     sqlConnection,
            connectionName: connectionName,
            environmentId:  environmentId,
            projectId:      env.ProjectId);
    }
}
