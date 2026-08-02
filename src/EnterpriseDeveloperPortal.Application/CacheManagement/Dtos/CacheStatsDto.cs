namespace EnterpriseDeveloperPortal.Application.CacheManagement.Dtos;

public class CacheStatsDto
{
    public long      EntryCount   { get; set; }
    public DateTime? LastClearedAt { get; set; }
    public string    Status       { get; set; } = "Active";
}
