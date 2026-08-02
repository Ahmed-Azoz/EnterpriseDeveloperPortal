using System.Collections.Concurrent;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;
using EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;

namespace EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs;

public sealed class InMemoryBackgroundJobService : IBackgroundJobService
{
    private readonly ConcurrentDictionary<string, BackgroundJobDto> _jobs;

    public InMemoryBackgroundJobService()
    {
        _jobs = new ConcurrentDictionary<string, BackgroundJobDto>(
            StringComparer.OrdinalIgnoreCase);

        Register(new BackgroundJobDto
        {
            Id          = "run-health-checks",
            Name        = "Run Health Checks",
            Description = "Executes all registered health checks and reports overall system status.",
            Category    = "Diagnostics",
            Status      = "Idle"
        });
        Register(new BackgroundJobDto
        {
            Id          = "compact-cache",
            Name        = "Compact Memory Cache",
            Description = "Removes the least-recently-used 25% of in-memory cache entries to reclaim memory.",
            Category    = "Maintenance",
            Status      = "Idle"
        });
        Register(new BackgroundJobDto
        {
            Id          = "reload-settings",
            Name        = "Reload Settings",
            Description = "Fetches all application settings from the database to warm any downstream caches.",
            Category    = "Configuration",
            Status      = "Idle"
        });
        Register(new BackgroundJobDto
        {
            Id          = "audit-report",
            Name        = "Generate Audit Report",
            Description = "Counts audit records created in the last 30 days and logs the summary.",
            Category    = "Reporting",
            Status      = "Idle"
        });
    }

    public IReadOnlyList<BackgroundJobDto> GetAll()
        => _jobs.Values.OrderBy(j => j.Name).ToList();

    public void RecordExecution(string jobId, bool success, long durationMs, string result)
    {
        if (!_jobs.TryGetValue(jobId, out var job)) return;

        job.LastRunAt     = DateTime.UtcNow;
        job.LastDurationMs = durationMs;
        job.LastResult    = result;
        job.LastSuccess   = success;
        job.Status        = success ? "Completed" : "Failed";
    }

    public void SetStatus(string jobId, string status)
    {
        if (_jobs.TryGetValue(jobId, out var job))
            job.Status = status;
    }

    private void Register(BackgroundJobDto job) => _jobs[job.Id] = job;
}
