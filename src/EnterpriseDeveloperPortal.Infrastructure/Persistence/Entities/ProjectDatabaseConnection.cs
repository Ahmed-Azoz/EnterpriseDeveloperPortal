namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for database-connection settings.
/// Uses <see cref="EnvironmentId"/> as both primary key and foreign key to
/// <see cref="ProjectEnvironment"/> (1-to-1 shared-primary-key pattern).
/// </summary>
public class ProjectDatabaseConnection
{
    /// <summary>Primary key — shared with the parent <see cref="ProjectEnvironment"/>.</summary>
    public Guid    EnvironmentId          { get; set; }
    public ProjectEnvironment Environment { get; set; } = null!;

    public string? DatabaseProvider       { get; set; }
    public string? Server                 { get; set; }
    public string? DatabaseName           { get; set; }
    public string? AuthenticationType     { get; set; }
    public string? Username               { get; set; }
    /// <summary>Password protected via ASP.NET Core Data Protection. Never store or log in plaintext.</summary>
    public string? EncryptedPassword      { get; set; }
    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }
    public int     ConnectionTimeout      { get; set; } = 30;
}
