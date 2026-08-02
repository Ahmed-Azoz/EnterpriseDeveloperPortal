using System.Text.RegularExpressions;
using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using EnterpriseDeveloperPortal.Application.Administration.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.SystemLogs;

public sealed class SystemLogService : ISystemLogService
{
    private readonly string _logDirectory;
    private readonly ILogger<SystemLogService> _logger;

    // Matches: 2026-08-02 10:30:45.123 +00:00 [INF] Message text
    private static readonly Regex LogLineRegex = new(
        @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} [+-]\d{2}:\d{2}) \[(\w{3})\] (.*)$",
        RegexOptions.Compiled);

    public SystemLogService(IConfiguration configuration, ILogger<SystemLogService> logger)
    {
        _logger = logger;
        var configuredPath = configuration["SystemLogs:LogPath"];
        _logDirectory = !string.IsNullOrWhiteSpace(configuredPath)
            ? configuredPath
            : Path.Combine(AppContext.BaseDirectory, "Logs");
    }

    public IReadOnlyList<string> GetAvailableLogFiles()
    {
        if (!Directory.Exists(_logDirectory))
            return Array.Empty<string>();

        return Directory.GetFiles(_logDirectory, "*.txt")
            .OrderByDescending(f => f)
            .Select(Path.GetFileName)
            .Where(f => f is not null)
            .Cast<string>()
            .ToList();
    }

    public async Task<IReadOnlyList<LogEntryDto>> GetRecentLogsAsync(
        int maxEntries = 200,
        string? levelFilter = null,
        CancellationToken ct = default)
    {
        var files = GetAvailableLogFiles();
        if (files.Count == 0)
        {
            return new[]
            {
                new LogEntryDto
                {
                    Timestamp = DateTime.UtcNow,
                    Level     = "INF",
                    Message   = $"No log files found in '{_logDirectory}'. " +
                                "Configure SystemLogs:LogPath in appsettings.json to point to the log directory."
                }
            };
        }

        var mostRecent = Path.Combine(_logDirectory, files[0]);
        var entries    = new List<LogEntryDto>();
        LogEntryDto? current = null;

        try
        {
            // Read with shared access so the file can be written to concurrently.
            await using var stream = new FileStream(mostRecent, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader       = new StreamReader(stream);
            string? line;
            while ((line = await reader.ReadLineAsync(ct)) is not null)
            {
                var match = LogLineRegex.Match(line);
                if (match.Success)
                {
                    if (current is not null) entries.Add(current);
                    current = new LogEntryDto
                    {
                        Timestamp = DateTime.TryParse(match.Groups[1].Value, out var ts) ? ts.ToUniversalTime() : DateTime.UtcNow,
                        Level     = match.Groups[2].Value,
                        Message   = match.Groups[3].Value
                    };
                }
                else if (current is not null && !string.IsNullOrWhiteSpace(line))
                {
                    // Continuation line (stack trace or multi-line message)
                    current.Exception = (current.Exception ?? string.Empty) + line + "\n";
                }
            }
            if (current is not null) entries.Add(current);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read log file {File}", mostRecent);
            return new[]
            {
                new LogEntryDto
                {
                    Timestamp = DateTime.UtcNow,
                    Level     = "WRN",
                    // Do not surface ex.Message — it may contain server path or OS details.
                    // The full exception is already captured by the LogWarning call above.
                    Message   = "Could not read the log file. See application logs for details."
                }
            };
        }

        // Most recent entries first, optionally filtered
        var result = entries.AsEnumerable().Reverse();

        if (!string.IsNullOrWhiteSpace(levelFilter) && levelFilter != "ALL")
            result = result.Where(e => string.Equals(e.Level, levelFilter, StringComparison.OrdinalIgnoreCase));

        return result.Take(maxEntries).ToList();
    }
}
