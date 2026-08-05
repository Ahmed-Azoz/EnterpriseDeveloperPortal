using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

/// <summary>
/// Fetches and parses Swagger / OpenAPI documents.
/// Implementations may cache documents by URL to avoid repeated remote fetches;
/// callers can request cache invalidation via <see cref="InvalidateCache"/>.
/// </summary>
public interface ISwaggerReader
{
    /// <summary>
    /// Returns the parsed Swagger document for <paramref name="swaggerUrl"/>.
    /// Implementations are expected to cache the result; successive calls with the
    /// same URL return the cached copy until it expires or is explicitly invalidated.
    /// </summary>
    Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the cached document for <paramref name="swaggerUrl"/> so the next call
    /// to <see cref="ReadAsync"/> fetches a fresh copy from the remote server.
    /// </summary>
    void InvalidateCache(string swaggerUrl);

    /// <summary>
    /// Removes all cached Swagger documents.
    /// Useful when a bulk "refresh all" action is needed.
    /// </summary>
    void InvalidateAll();
}
