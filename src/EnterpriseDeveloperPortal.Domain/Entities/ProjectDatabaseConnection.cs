namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Strongly-typed database-connection settings for a single <see cref="ProjectEnvironment"/>.
/// Replaces the former generic <c>ConfigurationJson</c> blob.
/// The password is stored encrypted; never expose it in DTOs or logs.
/// </summary>
public class ProjectDatabaseConnection
{
    public Guid    EnvironmentId          { get; set; }
    public string? DatabaseProvider       { get; set; }   // e.g. "SqlServer", "PostgreSQL"
    public string? Server                 { get; set; }
    public string? DatabaseName           { get; set; }
    public string? AuthenticationType     { get; set; }   // "SqlServer", "Windows", "AzureAD"
    public string? Username               { get; set; }
    public string? EncryptedPassword      { get; set; }   // protected via IEncryptionService
    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }
    public int     ConnectionTimeout      { get; set; } = 30;
}
