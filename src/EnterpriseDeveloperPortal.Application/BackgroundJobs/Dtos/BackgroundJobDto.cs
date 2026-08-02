namespace EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;

public class BackgroundJobDto
{
    public string   Id             { get; set; } = string.Empty;
    public string   Name           { get; set; } = string.Empty;
    public string   Description    { get; set; } = string.Empty;
    public string   Category       { get; set; } = string.Empty;
    public string   Status         { get; set; } = "Idle";   // Idle | Running | Completed | Failed
    public DateTime? LastRunAt     { get; set; }
    public long?    LastDurationMs { get; set; }
    public string?  LastResult     { get; set; }
    public bool     LastSuccess    { get; set; }
}
