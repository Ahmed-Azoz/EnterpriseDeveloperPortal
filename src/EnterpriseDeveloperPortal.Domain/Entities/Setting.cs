namespace EnterpriseDeveloperPortal.Domain.Entities;

public class Setting
{
    public Guid Id { get; set; }
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }
}
