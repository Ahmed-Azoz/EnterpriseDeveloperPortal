using System.ComponentModel.DataAnnotations;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;
using EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

// ── Request DTOs (JSON body for AJAX endpoints) ──────────────────────────────

public class CreateSettingRequest
{
    [Required, StringLength(500)]
    public string Key { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Value { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class UpdateSettingRequest
{
    [Required]
    public Guid Id { get; set; }

    [Required, StringLength(500)]
    public string Key { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Value { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class ToggleFeatureFlagRequest
{
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public string? Description { get; set; }
}

public class ReadSwaggerRequest
{
    [Required]
    public string Url { get; set; } = string.Empty;
}

// ── View Models (passed to Razor views) ──────────────────────────────────────

public class TokenConfigViewModel
{
    public string Issuer        { get; set; } = string.Empty;
    public string Audience      { get; set; } = string.Empty;
    public int    ExpiryMinutes { get; set; }
    public int    SecretLength  { get; set; }
    public string SecretSource  { get; set; } = string.Empty;
}

public class ProjectSettingsViewModel
{
    public List<ProjectSettingRow> Projects { get; set; } = new();
}

public class ProjectSettingRow
{
    public Guid    Id           { get; set; }
    public string  Name         { get; set; } = string.Empty;
    public string? Description  { get; set; }
    public string  CategoryName { get; set; } = string.Empty;
}

public class ConfigSectionViewModel
{
    public string                   Name    { get; set; } = string.Empty;
    public List<ConfigEntryViewModel> Entries { get; set; } = new();
}

public class ConfigEntryViewModel
{
    public string Key       { get; set; } = string.Empty;
    public string Value     { get; set; } = string.Empty;
    public bool   Sensitive { get; set; }
}
