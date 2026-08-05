using System.Data.Common;

namespace EnterpriseDeveloperPortal.Application.Common.Models;

/// <summary>
/// Wraps a <see cref="DbConnection"/> with the metadata needed for audit logging.
/// Obtained exclusively from <c>IDatabaseConnectionFactory</c>.
/// The concrete type is always <c>SqlConnection</c>; the abstraction keeps the
/// Application layer free of infrastructure package references.
/// </summary>
public sealed class DatabaseConnection : IAsyncDisposable
{
    /// <summary>The underlying ADO.NET connection. Call <see cref="OpenAsync"/> before use.</summary>
    public DbConnection Connection { get; }

    /// <summary>Human-readable name for audit entries, e.g. <c>"a1b2c3d4.Production"</c>.</summary>
    public string ConnectionName { get; }

    /// <summary>The environment this connection belongs to.</summary>
    public Guid EnvironmentId { get; }

    /// <summary>The project this connection belongs to.</summary>
    public Guid? ProjectId { get; }

    public DatabaseConnection(
        DbConnection connection,
        string       connectionName,
        Guid         environmentId,
        Guid?        projectId)
    {
        Connection     = connection;
        ConnectionName = connectionName;
        EnvironmentId  = environmentId;
        ProjectId      = projectId;
    }

    /// <summary>Opens the underlying connection asynchronously.</summary>
    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        Connection.OpenAsync(cancellationToken);

    /// <inheritdoc />
    public async ValueTask DisposeAsync() =>
        await Connection.DisposeAsync();
}
