namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

public class SwaggerOperationDto
{
    public string Path { get; set; } = null!;
    public string Method { get; set; } = null!; // GET only supported
    public string OperationId { get; set; } = null!;
    public string? Summary { get; set; }
    public List<SwaggerParameterDto> Parameters { get; set; } = new();
}
