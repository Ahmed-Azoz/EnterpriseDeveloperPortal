namespace EnterpriseDeveloperPortal.Application.Administration.Dtos;

public class LogEntryDto
{
    public DateTime Timestamp  { get; set; }
    public string   Level      { get; set; } = "INF";
    public string   Message    { get; set; } = string.Empty;
    public string?  Exception  { get; set; }
}
