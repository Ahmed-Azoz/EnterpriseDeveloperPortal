using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Explorer;

/// <summary>
/// Dynamic query service. Accepts entity names as strings and returns plain dictionaries.
/// Persistence entity types are never part of the public API surface.
/// </summary>
public interface IDynamicQueryService
{
    Task<Result<PagedResult<Dictionary<string, object?>>>> QueryAsync(
        ExplorerQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<int>> ExecuteUpdateAsync(
        ExplorerQueryRequest request,
        Dictionary<string, object?> updateValues,
        CancellationToken cancellationToken = default);

    Task<Result<int>> ExecuteDeleteAsync(
        ExplorerQueryRequest request,
        CancellationToken cancellationToken = default);
}
