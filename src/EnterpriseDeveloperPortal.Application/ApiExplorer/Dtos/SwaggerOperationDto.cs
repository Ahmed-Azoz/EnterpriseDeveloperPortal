namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

/// <summary>
/// Data-transfer object that represents a single HTTP operation parsed from a Swagger document.
/// Currently only GET operations are supported for execution.
/// </summary>
public class SwaggerOperationDto
{
    /// <summary>Gets or sets the URL path of the operation (e.g. <c>"/api/projects"</c>).</summary>
    public string Path { get; set; } = null!;

    /// <summary>Gets or sets the HTTP method (e.g. <c>"GET"</c>). Only GET is currently supported.</summary>
    public string Method { get; set; } = null!;

    /// <summary>Gets or sets the unique operation identifier from the Swagger document.</summary>
    public string OperationId { get; set; } = null!;

    /// <summary>Gets or sets an optional human-readable summary of what the operation does.</summary>
    public string? Summary { get; set; }

    /// <summary>Gets or sets the list of parameters accepted by this operation.</summary>
    public List<SwaggerParameterDto> Parameters { get; set; } = new();
}
