using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.SqlExplorer;

/// <summary>
/// Authorizes SQL Explorer operations by inspecting the environment's feature flags
/// (<c>SqlExplorerEnabled</c>, <c>UpdateEnabled</c>, <c>DeleteEnabled</c>)
/// and verifying the calling user is authenticated.
/// <para>
/// This is the <em>feature-flag layer</em> of authorization — the full permission-matrix
/// model (per user, per table, per column) is out of scope for Sprint 2 and is captured
/// as a backlog item.
/// </para>
/// </summary>
public sealed class SqlAuthorizationService : ISqlAuthorizationService
{
    private readonly IProjectEnvironmentRepository _environments;
    private readonly ICurrentUserService           _currentUser;
    private readonly ILogger<SqlAuthorizationService> _logger;

    public SqlAuthorizationService(
        IProjectEnvironmentRepository environments,
        ICurrentUserService currentUser,
        ILogger<SqlAuthorizationService> logger)
    {
        _environments = environments;
        _currentUser  = currentUser;
        _logger       = logger;
    }

    public async Task<Result> AuthorizeAsync(
        Guid              environmentId,
        SqlOperation      operation,
        CancellationToken cancellationToken = default)
    {
        // 1. User must be authenticated
        if (_currentUser.UserId is null)
        {
            _logger.LogWarning("SQL Explorer authorization denied: unauthenticated request.");
            return Result.Failure("You must be signed in to use the SQL Explorer.");
        }

        // 2. Load the environment + its feature flags
        var env = await _environments.GetByIdAsync(environmentId, cancellationToken);
        if (env is null)
            return Result.Failure("Environment not found.");

        var features = env.Features;
        if (features is null)
            return Result.Failure("Feature configuration is missing for this environment.");

        // 3. SQL Explorer must be enabled for the environment
        if (!features.SqlExplorerEnabled)
        {
            _logger.LogWarning(
                "SQL Explorer authorization denied: SqlExplorerEnabled=false for environment {Id}.",
                environmentId);
            return Result.Failure("SQL Explorer is not enabled for this environment.");
        }

        // 4. Operation-specific checks
        if (operation == SqlOperation.Update && !features.UpdateEnabled)
        {
            _logger.LogWarning(
                "SQL Explorer authorization denied: UpdateEnabled=false for environment {Id}.",
                environmentId);
            return Result.Failure("Update operations are not permitted for this environment.");
        }

        if (operation == SqlOperation.Delete && !features.DeleteEnabled)
        {
            _logger.LogWarning(
                "SQL Explorer authorization denied: DeleteEnabled=false for environment {Id}.",
                environmentId);
            return Result.Failure("Delete operations are not permitted for this environment.");
        }

        _logger.LogInformation(
            "SQL Explorer authorization granted: user={User}, env={Env}, op={Op}.",
            _currentUser.UserName, environmentId, operation);

        return Result.Success();
    }
}
