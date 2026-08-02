namespace EnterpriseDeveloperPortal.Domain.Entities;

public class Permission
{
    public Guid Id { get; set; }
    public Guid? ProjectId { get; set; }
    public string ResourceType { get; set; } = null!; // e.g., Project, Database, Table, Column, API
    public string ResourceIdentifier { get; set; } = null!; // e.g., db name, table name, API path
    public string Action { get; set; } = null!; // e.g., Read, Write, Execute
    public string? Description { get; set; }
}
