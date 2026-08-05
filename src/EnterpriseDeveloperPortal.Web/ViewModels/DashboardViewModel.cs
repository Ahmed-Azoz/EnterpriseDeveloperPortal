using EnterpriseDeveloperPortal.Application.Monitoring;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

public class DashboardViewModel
{
    // ── Stat cards ────────────────────────────────────────────────────────────
    public int NumberOfProjects             { get; set; }
    public int NumberOfApis                 { get; set; }
    public int NumberOfTables               { get; set; }
    public int NumberOfUsers                { get; set; }
    public int NumberOfResources            { get; set; }
    public int NumberOfDatabaseConnections  { get; set; }
    public int NumberOfApiConnections       { get; set; }

    // ── Connection health ─────────────────────────────────────────────────────
    public int OnlineConnections  { get; set; }
    public int OfflineConnections { get; set; }
    public int WarningConnections { get; set; }
    public IReadOnlyList<ConnectionHealthRecord> ConnectionHealthItems { get; set; } = [];
    public IReadOnlyList<ApiHealthRecord>        ApiHealthItems        { get; set; } = [];

    // ── Activity ──────────────────────────────────────────────────────────────
    public List<AuditViewModel>          RecentActivities   { get; set; } = new();
    public List<AuditViewModel>          RecentSqlActivity  { get; set; } = new();
    public List<AuditViewModel>          RecentApiActivity  { get; set; } = new();
    public List<ProjectSummaryViewModel> RecentProjects     { get; set; } = new();
    public List<TopProjectViewModel>     TopProjects        { get; set; } = new();
    public List<TopUserViewModel>        TopUsers           { get; set; } = new();

    // ── System ────────────────────────────────────────────────────────────────
    public SystemStatusViewModel SystemStatus { get; set; } = new();
}

public class AuditViewModel
{
    public DateTime Timestamp    { get; set; }
    public string   EventType    { get; set; } = null!;
    public string?  UserName     { get; set; }
    public string?  Action       { get; set; }
    public string?  ResourceType { get; set; }
}

public class ProjectSummaryViewModel
{
    public Guid    Id          { get; set; }
    public string  Name        { get; set; } = null!;
    public string? Description { get; set; }
}

public class TopProjectViewModel
{
    public Guid   ProjectId    { get; set; }
    public int    ActivityCount { get; set; }
}

public class TopUserViewModel
{
    public string? UserName      { get; set; }
    public int     ActivityCount { get; set; }
}

public class SystemStatusViewModel
{
    public int Cpu            { get; set; }
    public int Memory         { get; set; }
    public int UptimeMinutes  { get; set; }
}
