namespace EnterpriseDeveloperPortal.Application.Projects.Dtos;

/// <summary>
/// Data-transfer object that represents a project integration returned by query handlers.
/// </summary>
public class ProjectIntegrationDto
{
    /// <summary>Gets or sets the unique identifier of the integration.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the ID of the project this integration belongs to.</summary>
    public Guid ProjectId { get; set; }

    /// <summary>Gets or sets the integration type identifier (e.g. <c>"GitHub"</c>, <c>"Slack"</c>).</summary>
    public string IntegrationType { get; set; } = null!;

    /// <summary>Gets or sets an optional JSON blob containing connection-specific configuration.</summary>
    public string? ConfigurationJson { get; set; }
}
