namespace EnterpriseDeveloperPortal.Application.Reports;

public enum ReportType { Audit, SqlActivity, ApiActivity, ProjectActivity, UserActivity }
public enum ReportFormat { Csv, Excel }

/// <summary>
/// Generates tabular reports from audit and activity data.
/// Supports CSV and Excel (XLSX) export formats.
/// </summary>
public interface IReportService
{
    /// <summary>
    /// Generates a report as a byte array ready for HTTP download.
    /// </summary>
    /// <param name="type">Which report to generate.</param>
    /// <param name="format">Output format.</param>
    /// <param name="from">Inclusive start of the date range (UTC). Null = no lower bound.</param>
    /// <param name="to">Inclusive end of the date range (UTC). Null = no upper bound.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>File bytes and suggested file name.</returns>
    Task<(byte[] Data, string FileName, string ContentType)> GenerateAsync(
        ReportType        type,
        ReportFormat      format,
        DateTime?         from,
        DateTime?         to,
        CancellationToken cancellationToken = default);
}
