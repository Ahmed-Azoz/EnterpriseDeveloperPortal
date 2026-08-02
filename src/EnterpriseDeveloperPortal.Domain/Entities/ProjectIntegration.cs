namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// Domain entity that represents an external integration associated with a <see cref="Project"/>.
/// Each integration has a type identifier (e.g. <c>"GitHub"</c>, <c>"Jira"</c>) and an
/// optional JSON configuration blob holding connection-specific settings.
/// </summary>
public class ProjectIntegration
{
    /// <summary>Gets or sets the unique identifier for this integration.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the ID of the <see cref="Project"/> this integration belongs to.</summary>
    public Guid ProjectId { get; set; }

    /// <summary>Gets or sets the integration type identifier (e.g. <c>"GitHub"</c>, <c>"Slack"</c>).</summary>
    public string IntegrationType { get; set; } = null!;

    /// <summary>
    /// Gets or sets an optional JSON blob containing connection-specific configuration for
    /// this integration.  The schema varies by <see cref="IntegrationType"/>.
    /// </summary>
    public string? ConfigurationJson { get; set; }
}
