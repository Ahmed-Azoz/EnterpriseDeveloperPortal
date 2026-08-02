namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

public class SwaggerApiDto
{
    public string Url { get; set; } = null!;
    public string? Title { get; set; }
    public string? Version { get; set; }
    public List<SwaggerOperationDto> Operations { get; set; } = new();
}
