namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

public class ProjectApiConfigurationDto
{
    public Guid    EnvironmentId        { get; set; }
    public string? SwaggerUrl           { get; set; }
    public string? TokenApiUrl          { get; set; }
    public string? AuthenticationType   { get; set; }
    public string? ClientId             { get; set; }
    /// <summary><see langword="true"/> when an encrypted client secret is stored; the plaintext is never exposed.</summary>
    public bool    HasClientSecret      { get; set; }
    public string? ApiVersion           { get; set; }
    public int     TimeoutSeconds       { get; set; }
}
