namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

public class ProjectDatabaseConnectionDto
{
    public Guid    EnvironmentId          { get; set; }
    public string? DatabaseProvider       { get; set; }
    public string? Server                 { get; set; }
    public string? DatabaseName           { get; set; }
    public string? AuthenticationType     { get; set; }
    public string? Username               { get; set; }
    /// <summary><see langword="true"/> when an encrypted password is stored; the plaintext is never exposed.</summary>
    public bool    HasPassword            { get; set; }
    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }
    public int     ConnectionTimeout      { get; set; }
}
