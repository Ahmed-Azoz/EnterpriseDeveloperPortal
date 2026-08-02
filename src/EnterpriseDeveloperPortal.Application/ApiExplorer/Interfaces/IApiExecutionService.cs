using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

/// <summary>
/// Executes HTTP requests against a discovered API operation.
/// Only GET operations are currently supported.
/// </summary>
public interface IApiExecutionService
{
    /// <summary>
    /// Sends a GET request to the specified <paramref name="operation"/> on the given
    /// <paramref name="swagger"/> API and returns the raw response body.
    /// </summary>
    /// <param name="swagger">The parsed Swagger descriptor for the target API.</param>
    /// <param name="operation">The specific operation to invoke.</param>
    /// <param name="queryParameters">Query-string parameters to append to the request URL.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="Result{T}"/> containing the raw response body on success.</returns>
    Task<Result<string>> ExecuteGetAsync(
        SwaggerApiDto           swagger,
        SwaggerOperationDto     operation,
        Dictionary<string, string?> queryParameters,
        CancellationToken       cancellationToken = default);
}
