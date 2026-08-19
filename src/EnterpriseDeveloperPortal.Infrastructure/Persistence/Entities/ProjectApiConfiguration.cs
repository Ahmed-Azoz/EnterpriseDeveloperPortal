namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for API / Swagger configuration.
/// Uses <see cref="EnvironmentId"/> as both primary key and foreign key to
/// <see cref="ProjectEnvironment"/> (1-to-1 shared-primary-key pattern).
/// </summary>
public class ProjectApiConfiguration
{
    /// <summary>Primary key — shared with the parent <see cref="ProjectEnvironment"/>.</summary>
    public Guid    EnvironmentId         { get; set; }
    public ProjectEnvironment Environment { get; set; } = null!;

    public string? SwaggerUrl            { get; set; }
    public string? TokenApiUrl           { get; set; }

    /// <summary>"None", "ClientCredentials", "Bearer", "Basic", or "ApiKey".</summary>
    public string? AuthenticationType    { get; set; }

    // ClientCredentials (OAuth2) fields — unchanged.
    public string? ClientId              { get; set; }
    /// <summary>Client secret protected via ASP.NET Core Data Protection. Never store or log in plaintext.</summary>
    public string? EncryptedClientSecret { get; set; }

    // Bearer token auth.
    /// <summary>Bearer token protected via ASP.NET Core Data Protection. Never store or log in plaintext.</summary>
    public string? EncryptedBearerToken  { get; set; }

    // Basic auth.
    public string? BasicUsername         { get; set; }
    /// <summary>Basic-auth password protected via ASP.NET Core Data Protection. Never store or log in plaintext.</summary>
    public string? EncryptedBasicPassword { get; set; }

    // API key auth.
    public string? ApiKeyHeaderName      { get; set; }
    /// <summary>API key protected via ASP.NET Core Data Protection. Never store or log in plaintext.</summary>
    public string? EncryptedApiKey       { get; set; }

    public string? ApiVersion            { get; set; }
    public int     TimeoutSeconds        { get; set; } = 30;
}
