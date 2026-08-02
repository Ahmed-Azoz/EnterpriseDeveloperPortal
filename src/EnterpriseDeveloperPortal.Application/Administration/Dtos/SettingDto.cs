namespace EnterpriseDeveloperPortal.Application.Administration.Dtos;

public class SettingDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }
}
