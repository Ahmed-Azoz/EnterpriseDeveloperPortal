namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

/// <summary>
/// Data-transfer object that represents a parsed Swagger / OpenAPI document.
/// Returned by <c>ReadSwaggerQueryHandler</c> after fetching and parsing the remote document.
/// </summary>
public class SwaggerApiDto
{
    /// <summary>Gets or sets the absolute URL of the Swagger document that was read.</summary>
    public string Url { get; set; } = null!;

    /// <summary>
    /// Gets or sets the resolved, absolute API base URL used to execute operations.
    /// <para>
    /// Derived from the OpenAPI document's <c>servers</c> array (the first entry),
    /// resolved against the document's own origin when the server URL is relative
    /// (e.g. <c>/api/v3</c>). This is distinct from <see cref="Url"/> (the OpenAPI
    /// document URL itself, e.g. <c>.../openapi.json</c>) and MUST be used as the
    /// base when building request URLs so that servers like <c>/api/v3</c> are not lost.
    /// </para>
    /// </summary>
    public string BaseUrl { get; set; } = null!;

    /// <summary>Gets or sets the API title extracted from the document's <c>info.title</c> field.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets the API version string extracted from <c>info.version</c>.</summary>
    public string? Version { get; set; }

    /// <summary>Gets or sets the list of operations (endpoints) discovered in the document.</summary>
    public List<SwaggerOperationDto> Operations { get; set; } = new();
}
