using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

/// <summary>
/// Executes HTTP requests against a discovered API operation.
/// Only GET operations are currently supported.
/// </summary>
public interface IApiExecutionService
{
    /// <summary>
    /// Sends a GET request and returns the raw response body as a string.
    /// Used by the legacy manual-URL flow (<c>ExecuteApiCommandHandler</c>).
    /// </summary>
    Task<Result<string>> ExecuteGetAsync(
        SwaggerApiDto               swagger,
        SwaggerOperationDto         operation,
        Dictionary<string, string?> queryParameters,
        CancellationToken           cancellationToken = default);

    /// <summary>
    /// Sends a GET request using credentials from <paramref name="apiConfig"/> for token
    /// acquisition, and returns a rich <see cref="ApiExecutionResult"/> including status
    /// code, response size, and duration.
    /// Used by the environment-driven API Explorer flow.
    /// </summary>
    Task<Result<ApiExecutionResult>> ExecuteGetAsync(
        SwaggerApiDto                swagger,
        SwaggerOperationDto          operation,
        Dictionary<string, string?>  queryParameters,
        ProjectApiConfiguration?     apiConfig,
        CancellationToken            cancellationToken = default);
}
