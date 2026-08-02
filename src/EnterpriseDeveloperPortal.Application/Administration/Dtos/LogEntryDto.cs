namespace EnterpriseDeveloperPortal.Application.Administration.Dtos;

/// <summary>
/// Data-transfer object that represents a single structured log entry parsed from the application log files.
/// </summary>
public class LogEntryDto
{
    /// <summary>Gets or sets the UTC timestamp of the log entry.</summary>
    public DateTime Timestamp  { get; set; }

    /// <summary>Gets or sets the log level abbreviation (e.g. <c>"INF"</c>, <c>"WRN"</c>, <c>"ERR"</c>).</summary>
    public string   Level      { get; set; } = "INF";

    /// <summary>Gets or sets the rendered log message.</summary>
    public string   Message    { get; set; } = string.Empty;

    /// <summary>Gets or sets the exception text if the entry was logged with an exception, or <see langword="null"/> otherwise.</summary>
    public string?  Exception  { get; set; }
}
