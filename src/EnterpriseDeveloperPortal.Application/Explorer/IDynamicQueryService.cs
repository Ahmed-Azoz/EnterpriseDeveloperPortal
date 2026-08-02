using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Explorer;

public interface IDynamicQueryService
{
    Task<Result<PagedResult<TDto>>> QueryAsync<TDto>(QueryRequest<TDto> request, CancellationToken cancellationToken = default) where TDto : class;
    Task<Result<int>> ExecuteUpdateAsync<TDto>(QueryRequest<TDto> request, Dictionary<string, object?> updateValues, CancellationToken cancellationToken = default) where TDto : class;
    Task<Result<int>> ExecuteDeleteAsync<TDto>(QueryRequest<TDto> request, CancellationToken cancellationToken = default) where TDto : class;
}
