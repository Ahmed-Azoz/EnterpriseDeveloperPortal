namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

/// <summary>
/// Data-transfer object that represents a parsed Swagger / OpenAPI document.
/// Returned by <c>ReadSwaggerQueryHandler</c> after fetching and parsing the remote document.
/// </summary>
public class SwaggerApiDto
{
    /// <summary>Gets or sets the absolute URL of the Swagger document that was read.</summary>
    public string Url { get; set; } = null!;

    /// <summary>Gets or sets the API title extracted from the document's <c>info.title</c> field.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets the API version string extracted from <c>info.version</c>.</summary>
    public string? Version { get; set; }

    /// <summary>Gets or sets the list of operations (endpoints) discovered in the document.</summary>
    public List<SwaggerOperationDto> Operations { get; set; } = new();
}
