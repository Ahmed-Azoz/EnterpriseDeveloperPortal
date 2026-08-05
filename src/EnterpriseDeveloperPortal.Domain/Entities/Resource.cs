namespace EnterpriseDeveloperPortal.Domain.Entities;

/// <summary>
/// A named, typed resource within a project environment that permissions are attached to.
/// Examples: a database table, a REST API endpoint, a database view.
/// </summary>
public class Resource
{
    public Guid         Id            { get; set; }

    /// <summary>Project that owns this resource. Null = system-wide resource.</summary>
    public Guid?        ProjectId     { get; set; }

    /// <summary>Environment this resource lives in. Null = applies to all environments.</summary>
    public Guid?        EnvironmentId { get; set; }

    public ResourceType ResourceType  { get; set; }

    /// <summary>The logical name of the resource (e.g. table name, endpoint path, view name).</summary>
    public string       ResourceName  { get; set; } = null!;

    public string?      Description   { get; set; }
}
