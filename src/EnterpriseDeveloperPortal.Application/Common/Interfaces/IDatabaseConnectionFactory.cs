using EnterpriseDeveloperPortal.Application.Common.Models;

namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// The single authorised point for creating connections to project databases.
/// <para>
/// Every SqlConnection used by the SQL Explorer or any other feature that targets
/// an external project database MUST be obtained through this factory.
/// Direct instantiation of <c>SqlConnection</c> outside this factory is prohibited.
/// </para>
/// </summary>
public interface IDatabaseConnectionFactory
{
    /// <summary>
    /// Loads the <c>ProjectDatabaseConnection</c> for <paramref name="environmentId"/>,
    /// decrypts the stored credentials, and returns a <see cref="DatabaseConnection"/>
    /// wrapper that owns the underlying <c>SqlConnection</c>.
    /// <para>
    /// The caller is responsible for opening and disposing the returned connection.
    /// </para>
    /// </summary>
    /// <param name="environmentId">The environment whose DB connection to load.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A <see cref="DatabaseConnection"/> ready to be opened, or <see langword="null"/>
    /// if the environment has no configured database connection.
    /// </returns>
    Task<DatabaseConnection?> CreateAsync(
        Guid              environmentId,
        CancellationToken cancellationToken = default);
}
