using EnterpriseDeveloperPortal.Application.Projects.Dtos;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

public class DashboardViewModel
{
    public int NumberOfProjects { get; set; }
    public int NumberOfApis { get; set; }
    public int NumberOfTables { get; set; }
    public int NumberOfUsers { get; set; }

    public List<AuditViewModel> RecentActivities { get; set; } = new();
    public List<ProjectSummaryViewModel> RecentProjects { get; set; } = new();

    public SystemStatusViewModel SystemStatus { get; set; } = new();
}

public class AuditViewModel
{
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = null!;
    public string? UserName { get; set; }
    public string? Action { get; set; }
    public string? ResourceType { get; set; }
}

public class ProjectSummaryViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}

public class SystemStatusViewModel
{
    public int Cpu { get; set; }
    public int Memory { get; set; }
    public int UptimeMinutes { get; set; }
}
