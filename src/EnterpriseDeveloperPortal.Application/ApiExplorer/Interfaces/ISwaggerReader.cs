using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

/// <summary>
/// Reads and parses a Swagger / OpenAPI document from a given URL.
/// </summary>
public interface ISwaggerReader
{
    /// <summary>
    /// Fetches the Swagger document at <paramref name="swaggerUrl"/> and returns a parsed
    /// <see cref="SwaggerApiDto"/>, or <see langword="null"/> if the document could not be retrieved.
    /// </summary>
    /// <param name="swaggerUrl">The absolute URL of the Swagger JSON or YAML endpoint.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default);
}
