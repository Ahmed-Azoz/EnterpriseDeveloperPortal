namespace EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;

/// <summary>
/// Data-transfer object that represents the current state of a named background job.
/// Returned by <see cref="Interfaces.IBackgroundJobService.GetAll"/>.
/// </summary>
public class BackgroundJobDto
{
    /// <summary>Gets or sets the unique machine-readable identifier of the job (e.g. <c>"run-health-checks"</c>).</summary>
    public string   Id             { get; set; } = string.Empty;

    /// <summary>Gets or sets the human-readable display name of the job.</summary>
    public string   Name           { get; set; } = string.Empty;

    /// <summary>Gets or sets a short description of what the job does.</summary>
    public string   Description    { get; set; } = string.Empty;

    /// <summary>Gets or sets the category grouping for this job (displayed in the UI).</summary>
    public string   Category       { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current status of the job.
    /// Valid values: <c>"Idle"</c>, <c>"Running"</c>, <c>"Completed"</c>, <c>"Failed"</c>.
    /// </summary>
    public string   Status         { get; set; } = "Idle";

    /// <summary>Gets or sets the UTC date and time of the last execution, or <see langword="null"/> if never run.</summary>
    public DateTime? LastRunAt     { get; set; }

    /// <summary>Gets or sets the wall-clock duration of the last execution in milliseconds, or <see langword="null"/> if never run.</summary>
    public long?    LastDurationMs { get; set; }

    /// <summary>Gets or sets a human-readable summary of the last execution's outcome.</summary>
    public string?  LastResult     { get; set; }

    /// <summary>Gets or sets a value indicating whether the last execution completed without error.</summary>
    public bool     LastSuccess    { get; set; }
}
