using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Reports;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Provides report download and preview endpoints.
/// All reports are generated on-demand from live audit data.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public class ReportController : Controller
{
    private readonly IReportService _reports;

    public ReportController(IReportService reports) => _reports = reports;

    /// <summary>Renders the reports landing page.</summary>
    [HttpGet]
    public IActionResult Index()
    {
        ViewData["Title"]           = "Reports";
        ViewData["AdminActivePage"] = "Reports";
        return View();
    }

    /// <summary>
    /// Downloads a report as CSV or Excel.
    /// </summary>
    /// <param name="type">Report type: Audit, SqlActivity, ApiActivity, ProjectActivity, UserActivity.</param>
    /// <param name="format">File format: Csv or Excel.</param>
    /// <param name="from">ISO-8601 start date (UTC). Defaults to 30 days ago.</param>
    /// <param name="to">ISO-8601 end date (UTC). Defaults to now.</param>
    [HttpGet]
    public async Task<IActionResult> Download(
        ReportType    type   = ReportType.Audit,
        ReportFormat  format = ReportFormat.Csv,
        DateTime?     from   = null,
        DateTime?     to     = null,
        CancellationToken ct = default)
    {
        var effectiveFrom = from ?? DateTime.UtcNow.AddDays(-30);
        var effectiveTo   = to   ?? DateTime.UtcNow;

        var (data, fileName, contentType) = await _reports.GenerateAsync(
            type, format, effectiveFrom, effectiveTo, ct);

        return File(data, contentType, fileName);
    }
}
