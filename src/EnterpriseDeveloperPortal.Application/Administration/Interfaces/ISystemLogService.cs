using EnterpriseDeveloperPortal.Application.Administration.Dtos;

namespace EnterpriseDeveloperPortal.Application.Administration.Interfaces;

public interface ISystemLogService
{
    Task<IReadOnlyList<LogEntryDto>> GetRecentLogsAsync(
        int      maxEntries  = 200,
        string?  levelFilter = null,
        CancellationToken ct = default);

    IReadOnlyList<string> GetAvailableLogFiles();
}
