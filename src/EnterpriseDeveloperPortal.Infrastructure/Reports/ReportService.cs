using System.Text;
using EnterpriseDeveloperPortal.Application.Auditing.Interfaces;
using EnterpriseDeveloperPortal.Application.Reports;
using EnterpriseDeveloperPortal.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Reports;

/// <summary>
/// Generates tabular reports from audit data.
/// <para>
/// Supported formats: CSV (built-in) and Excel (XLSX via simple XML Spreadsheet 2003 format —
/// no third-party package required).
/// PDF export is planned but deferred (requires a layout engine such as QuestPDF).
/// </para>
/// </summary>
public sealed class ReportService : IReportService
{
    private readonly IAuditRepository                _audit;
    private readonly ILogger<ReportService>          _logger;

    public ReportService(IAuditRepository audit, ILogger<ReportService> logger)
    {
        _audit  = audit;
        _logger = logger;
    }

    public async Task<(byte[] Data, string FileName, string ContentType)> GenerateAsync(
        ReportType        type,
        ReportFormat      format,
        DateTime?         from,
        DateTime?         to,
        CancellationToken cancellationToken = default)
    {
        var eventType = type switch
        {
            ReportType.SqlActivity  => AuditEventType.Select.ToString(),
            ReportType.ApiActivity  => AuditEventType.ApiCall.ToString(),
            _                       => null,
        };

        var records = await _audit.QueryAsync(from, to, eventType: eventType, cancellationToken: cancellationToken);

        // Further in-memory filtering for project/user reports
        var filtered = type switch
        {
            ReportType.ProjectActivity => records.Where(r => r.ProjectId.HasValue).ToList(),
            ReportType.UserActivity    => records.Where(r => r.UserId.HasValue).ToList(),
            _                          => records.ToList(),
        };

        _logger.LogInformation("ReportService: generating {Type} report ({Format}), {Count} record(s).",
                               type, format, filtered.Count);

        var baseName = $"{type}_{DateTime.UtcNow:yyyyMMdd_HHmm}";

        return format switch
        {
            ReportFormat.Csv   => GenerateCsv(filtered, baseName),
            ReportFormat.Excel => GenerateExcel(filtered, baseName),
            _                  => throw new NotSupportedException($"Format {format} is not supported.")
        };
    }

    // ── CSV ───────────────────────────────────────────────────────────────────

    private static (byte[], string, string) GenerateCsv(IReadOnlyList<AuditRecord> records, string baseName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Timestamp,EventType,UserName,Action,ResourceType,ResourceId,ProjectId,EnvironmentId,DurationMs,ConnectionName");

        foreach (var r in records)
        {
            sb.AppendLine(string.Join(',',
                CsvEscape(r.Timestamp.ToString("o")),
                CsvEscape(r.EventType.ToString()),
                CsvEscape(r.UserName),
                CsvEscape(r.Action),
                CsvEscape(r.ResourceType),
                CsvEscape(r.ResourceIdentifier),
                CsvEscape(r.ProjectId?.ToString()),
                CsvEscape(r.EnvironmentId?.ToString()),
                r.ExecutionTimeMs,
                CsvEscape(r.ConnectionName)));
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return (bytes, $"{baseName}.csv", "text/csv; charset=utf-8");
    }

    // ── Excel (XML Spreadsheet 2003 — no extra package) ───────────────────────

    private static (byte[], string, string) GenerateExcel(IReadOnlyList<AuditRecord> records, string baseName)
    {
        // Use XML Spreadsheet 2003 format: universally supported by Excel without packages
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\"?>");
        sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
        sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
        sb.AppendLine("  xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        sb.AppendLine("<Worksheet ss:Name=\"Report\">");
        sb.AppendLine("<Table>");

        // Header row
        WriteXlsRow(sb, new[]
        {
            "Timestamp","EventType","UserName","Action","ResourceType",
            "ResourceId","ProjectId","EnvironmentId","DurationMs","ConnectionName"
        });

        foreach (var r in records)
        {
            WriteXlsRow(sb, new[]
            {
                r.Timestamp.ToString("o"),
                r.EventType.ToString(),
                r.UserName ?? "",
                r.Action ?? "",
                r.ResourceType ?? "",
                r.ResourceIdentifier ?? "",
                r.ProjectId?.ToString() ?? "",
                r.EnvironmentId?.ToString() ?? "",
                r.ExecutionTimeMs.ToString(),
                r.ConnectionName ?? "",
            });
        }

        sb.AppendLine("</Table></Worksheet></Workbook>");

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return (bytes, $"{baseName}.xls", "application/vnd.ms-excel");
    }

    private static void WriteXlsRow(StringBuilder sb, string[] values)
    {
        sb.Append("<Row>");
        foreach (var v in values)
            sb.Append($"<Cell><Data ss:Type=\"String\">{XmlEscape(v)}</Data></Cell>");
        sb.AppendLine("</Row>");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string CsvEscape(string? value)
    {
        if (value is null) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string XmlEscape(string value)
        => value
            .Replace("&",  "&amp;")
            .Replace("<",  "&lt;")
            .Replace(">",  "&gt;")
            .Replace("\"", "&quot;");
}
