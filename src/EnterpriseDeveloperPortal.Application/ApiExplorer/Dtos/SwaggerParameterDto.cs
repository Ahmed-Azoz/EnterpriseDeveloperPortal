namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

/// <summary>
/// Data-transfer object that represents a single parameter of a Swagger operation.
/// </summary>
public class SwaggerParameterDto
{
    /// <summary>Gets or sets the parameter name as declared in the Swagger document.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Gets or sets the parameter location: <c>"query"</c>, <c>"header"</c>, or <c>"path"</c>.</summary>
    public string In { get; set; } = null!;

    /// <summary>Gets or sets a value indicating whether this parameter must be supplied by the caller.</summary>
    public bool Required { get; set; }

    /// <summary>Gets or sets an optional human-readable description of the parameter.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the JSON schema type of the parameter (e.g. <c>"string"</c>, <c>"integer"</c>).</summary>
    public string? Type { get; set; }

    /// <summary>Gets or sets the allowed values when the parameter's schema declares an <c>enum</c>, or null otherwise.</summary>
    public List<string>? EnumValues { get; set; }
}
