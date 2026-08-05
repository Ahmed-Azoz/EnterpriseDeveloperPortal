namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Strongly-typed API / Swagger configuration for a single <see cref="ProjectEnvironment"/>.
/// The client secret is stored encrypted; never expose it in DTOs or logs.
/// </summary>
public class ProjectApiConfiguration
{
    public Guid    EnvironmentId          { get; set; }
    public string? SwaggerUrl             { get; set; }
    public string? TokenApiUrl            { get; set; }
    public string? AuthenticationType     { get; set; }   // "None", "Bearer", "ClientCredentials"
    public string? ClientId               { get; set; }
    public string? EncryptedClientSecret  { get; set; }   // protected via IEncryptionService
    public string? ApiVersion             { get; set; }
    public int     TimeoutSeconds         { get; set; } = 30;
}
