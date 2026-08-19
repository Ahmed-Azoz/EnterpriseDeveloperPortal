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

    /// <summary>"None", "ClientCredentials", "Bearer", "Basic", or "ApiKey".</summary>
    public string? AuthenticationType     { get; set; }

    // ClientCredentials (OAuth2) fields.
    public string? ClientId               { get; set; }
    public string? EncryptedClientSecret  { get; set; }   // protected via IEncryptionService

    // Bearer token auth.
    public string? EncryptedBearerToken   { get; set; }   // protected via IEncryptionService

    // Basic auth.
    public string? BasicUsername          { get; set; }
    public string? EncryptedBasicPassword { get; set; }   // protected via IEncryptionService

    // API key auth.
    public string? ApiKeyHeaderName       { get; set; }
    public string? EncryptedApiKey        { get; set; }   // protected via IEncryptionService

    public string? ApiVersion             { get; set; }
    public int     TimeoutSeconds         { get; set; } = 30;
}
