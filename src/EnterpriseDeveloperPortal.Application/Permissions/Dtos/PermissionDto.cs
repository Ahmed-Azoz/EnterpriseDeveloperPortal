namespace EnterpriseDeveloperPortal.Application.Permissions.Dtos;

public class PermissionDto
{
    public Guid Id { get; set; }
    public Guid? ProjectId { get; set; }
    public string ResourceType { get; set; } = null!;
    public string ResourceIdentifier { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string? Description { get; set; }
}
