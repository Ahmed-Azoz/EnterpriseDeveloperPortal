using EnterpriseDeveloperPortal.Application.Administration.Dtos;

namespace EnterpriseDeveloperPortal.Application.Administration.Interfaces;

/// <summary>
/// Service that reads structured log entries from the application's log files.
/// Implementations parse the on-disk log store and return <see cref="LogEntryDto"/> projections.
/// </summary>
public interface ISystemLogService
{
    /// <summary>
    /// Returns the most recent log entries, optionally filtered by severity level.
    /// </summary>
    /// <param name="maxEntries">Maximum number of entries to return (default 200).</param>
    /// <param name="levelFilter">
    /// Optional severity filter (e.g. <c>"ERR"</c>, <c>"WRN"</c>).
    /// Pass <see langword="null"/> to return entries of all levels.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<LogEntryDto>> GetRecentLogsAsync(
        int       maxEntries  = 200,
        string?   levelFilter = null,
        CancellationToken ct  = default);

    /// <summary>Returns the names of all log files available on disk.</summary>
    IReadOnlyList<string> GetAvailableLogFiles();
}
