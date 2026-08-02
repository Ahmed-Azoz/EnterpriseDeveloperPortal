namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

public class SwaggerParameterDto
{
    public string Name { get; set; } = null!;
    public string In { get; set; } = null!; // query, header, path
    public bool Required { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
}
