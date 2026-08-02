using EnterpriseDeveloperPortal.Application.BackgroundJobs.Dtos;

namespace EnterpriseDeveloperPortal.Application.BackgroundJobs.Interfaces;

public interface IBackgroundJobService
{
    IReadOnlyList<BackgroundJobDto> GetAll();
    void RecordExecution(string jobId, bool success, long durationMs, string result);
    void SetStatus(string jobId, string status);
}
