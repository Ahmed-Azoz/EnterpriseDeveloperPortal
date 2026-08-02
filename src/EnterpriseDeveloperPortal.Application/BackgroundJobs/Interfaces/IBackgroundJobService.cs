using EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;

namespace EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;

/// <summary>
/// Tracks in-memory state for named background jobs that can be triggered manually via the
/// administration UI.  Implementations maintain an in-memory list; state is not persisted
/// across application restarts.
/// </summary>
public interface IBackgroundJobService
{
    /// <summary>Returns all registered background jobs and their current status.</summary>
    IReadOnlyList<BackgroundJobDto> GetAll();

    /// <summary>Records the outcome of a job execution (duration, success flag, and result message).</summary>
    /// <param name="jobId">The unique identifier of the job.</param>
    /// <param name="success">Whether the execution completed without error.</param>
    /// <param name="durationMs">Wall-clock duration of the execution in milliseconds.</param>
    /// <param name="result">A human-readable summary of the execution outcome.</param>
    void RecordExecution(string jobId, bool success, long durationMs, string result);

    /// <summary>Sets the display status of a job (e.g. <c>"Running"</c>, <c>"Idle"</c>).</summary>
    /// <param name="jobId">The unique identifier of the job.</param>
    /// <param name="status">The new status string.</param>
    void SetStatus(string jobId, string status);
}
