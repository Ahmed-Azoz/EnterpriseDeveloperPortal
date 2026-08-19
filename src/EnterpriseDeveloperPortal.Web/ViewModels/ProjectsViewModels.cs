using System.ComponentModel.DataAnnotations;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

// ── Create / Edit project ──────────────────────────────────────────────────

public class ProjectEditViewModel
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = null!;

    [StringLength(2000)]
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public List<CategoryOption> Categories { get; set; } = new();
}

public class CategoryOption
{
    public Guid   Id   { get; set; }
    public string Name { get; set; } = null!;
}

public class CategoryCreateViewModel
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = null!;

    [StringLength(1000)]
    public string? Description { get; set; }
}

// ── Project Details page ───────────────────────────────────────────────────

public class ProjectDetailsViewModel
{
    public Guid                          Id           { get; set; }
    public string                        Name         { get; set; } = null!;
    public string?                       Description  { get; set; }
    public string?                       CategoryName { get; set; }
    public List<EnvironmentViewModel>    Environments { get; set; } = new();
}

public class EnvironmentViewModel
{
    public Guid            Id              { get; set; }
    public EnvironmentType EnvironmentType { get; set; }
    public string          Name            { get; set; } = null!;
    public bool            IsActive        { get; set; }

    public DatabaseConnectionViewModel? DatabaseConnection { get; set; }
    public ApiConfigurationViewModel?   ApiConfiguration   { get; set; }
    public FeatureViewModel?            Features           { get; set; }
}

// ── Database connection form ───────────────────────────────────────────────

public class DatabaseConnectionViewModel
{
    public Guid    EnvironmentId          { get; set; }
    public string? DatabaseProvider       { get; set; }
    public string? Server                 { get; set; }
    public string? DatabaseName           { get; set; }
    public string? AuthenticationType     { get; set; }
    public string? Username               { get; set; }
    public bool    HasPassword            { get; set; }
    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }
    public int     ConnectionTimeout      { get; set; } = 30;
}

public class SaveDatabaseConnectionViewModel
{
    public Guid    EnvironmentId          { get; set; }
    public string? DatabaseProvider       { get; set; }

    [StringLength(500)]
    public string? Server                 { get; set; }

    [StringLength(500)]
    public string? DatabaseName           { get; set; }

    public string? AuthenticationType     { get; set; }

    [StringLength(256)]
    public string? Username               { get; set; }

    /// <summary>Null = keep existing encrypted password. Empty = clear it.</summary>
    public string? NewPassword            { get; set; }

    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }

    [Range(1, 300)]
    public int     ConnectionTimeout      { get; set; } = 30;
}

// ── API configuration form ─────────────────────────────────────────────────

public class ApiConfigurationViewModel
{
    public Guid    EnvironmentId      { get; set; }
    public string? SwaggerUrl         { get; set; }
    public string? TokenApiUrl        { get; set; }
    public string? AuthenticationType { get; set; }
    public string? ClientId           { get; set; }
    public bool    HasClientSecret    { get; set; }
    public bool    HasBearerToken     { get; set; }
    public string? BasicUsername      { get; set; }
    public bool    HasBasicPassword   { get; set; }
    public string? ApiKeyHeaderName   { get; set; }
    public bool    HasApiKey          { get; set; }
    public string? ApiVersion         { get; set; }
    public int     TimeoutSeconds     { get; set; } = 30;
}

public class SaveApiConfigurationViewModel
{
    public Guid    EnvironmentId      { get; set; }

    [Url]
    [StringLength(2000)]
    public string? SwaggerUrl         { get; set; }

    [Url]
    [StringLength(2000)]
    public string? TokenApiUrl        { get; set; }

    /// <summary>"None", "ClientCredentials", "Bearer", "Basic", or "ApiKey".</summary>
    public string? AuthenticationType { get; set; }

    [StringLength(500)]
    public string? ClientId           { get; set; }

    /// <summary>Null = keep existing encrypted secret. Empty = clear it.</summary>
    public string? NewClientSecret    { get; set; }

    /// <summary>Null = keep existing encrypted token. Empty = clear it.</summary>
    public string? NewBearerToken     { get; set; }

    [StringLength(256)]
    public string? BasicUsername      { get; set; }

    /// <summary>Null = keep existing encrypted password. Empty = clear it.</summary>
    public string? NewBasicPassword   { get; set; }

    [StringLength(200)]
    public string? ApiKeyHeaderName   { get; set; }

    /// <summary>Null = keep existing encrypted key. Empty = clear it.</summary>
    public string? NewApiKey          { get; set; }

    [StringLength(50)]
    public string? ApiVersion         { get; set; }

    [Range(1, 300)]
    public int     TimeoutSeconds     { get; set; } = 30;
}

// ── Feature flags form ─────────────────────────────────────────────────────

public class FeatureViewModel
{
    public Guid EnvironmentId      { get; set; }
    public bool SqlExplorerEnabled { get; set; }
    public bool ApiExplorerEnabled { get; set; }
    public bool UpdateEnabled      { get; set; }
    public bool DeleteEnabled      { get; set; }
    public bool AuditEnabled       { get; set; }
    public bool ExportEnabled      { get; set; }
}

// ── Connection test requests ───────────────────────────────────────────────

public class TestDbConnectionRequest
{
    public Guid?   EnvironmentId      { get; set; }   // to retrieve existing encrypted password if NewPassword is null
    public string? DatabaseProvider   { get; set; }
    public string? Server             { get; set; }
    public string? DatabaseName       { get; set; }
    public string? AuthenticationType { get; set; }
    public string? Username           { get; set; }
    public string? NewPassword        { get; set; }   // plaintext only for the duration of this request
    public bool    EncryptConnection      { get; set; }
    public bool    TrustServerCertificate { get; set; }
    public int     ConnectionTimeout      { get; set; } = 30;
}

public class TestSwaggerConnectionRequest
{
    public string? SwaggerUrl     { get; set; }
    public int     TimeoutSeconds { get; set; } = 15;
}

public class TestApiConnectionRequest
{
    /// <summary>When supplied, the stored/existing encrypted secret is used unless a New* override is provided.</summary>
    public Guid?   EnvironmentId      { get; set; }

    [Url]
    [StringLength(2000)]
    public string? BaseUrl            { get; set; }

    /// <summary>"None", "ClientCredentials", "Bearer", "Basic", or "ApiKey".</summary>
    public string? AuthenticationType { get; set; }

    public string? ClientId           { get; set; }
    public string? NewClientSecret    { get; set; }
    public string? TokenApiUrl        { get; set; }

    public string? NewBearerToken     { get; set; }

    public string? BasicUsername      { get; set; }
    public string? NewBasicPassword   { get; set; }

    public string? ApiKeyHeaderName   { get; set; }
    public string? NewApiKey          { get; set; }

    [Range(1, 60)]
    public int     TimeoutSeconds     { get; set; } = 15;
}

public class DiscoverApiResourcesRequest
{
    public Guid EnvironmentId { get; set; }
}
