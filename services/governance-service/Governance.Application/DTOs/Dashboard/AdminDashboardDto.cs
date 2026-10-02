namespace Governance.Application.DTOs.Dashboard;

/// <summary>
/// Aggregated Dashboard Data Transfer Object for Admin executive monitoring.
/// Powers the entire AdminDashboardPage (/), matching all KPI cards, activity charts,
/// ticket queues, audit ledger, and platform overview.
/// </summary>
public sealed class AdminDashboardStatsDto
{
    public DashboardTopStatsDto TopStats { get; set; } = new();
    public DashboardUserActivityDto UserActivity { get; set; } = new();
    public DashboardTicketsQueueDto TicketsQueue { get; set; } = new();
    public AcademicOverviewDto AcademicOverview { get; set; } = new();
    public List<DashboardAuditLogDto> RecentAuditLogs { get; set; } = new();
    public SystemStatusDto SystemStatus { get; set; } = new();
    public List<CampusDistributionDto> CampusDistribution { get; set; } = new();
    public List<PendingTaskItemDto> PendingTasks { get; set; } = new();
}

public sealed class DashboardTopStatsDto
{
    public int TotalUsers { get; set; } = 12450;
    public string UsersDelta { get; set; } = "+12.4% vs last mo";
    public int SupportTickets { get; set; } = 24;
    public string TicketsQueueNote { get; set; } = "12 in queue";
    public int UrgentTicketsCount { get; set; } = 4;
    public int CourseNodes { get; set; } = 186;
    public int ActiveCampuses { get; set; } = 5;
    public int SystemAlerts { get; set; } = 3;
}

public sealed class DashboardUserActivityDto
{
    public int ActiveUsers { get; set; } = 8940;
    public string ActiveUsersDelta { get; set; } = "+7.2%";
    public int NewSignups { get; set; } = 412;
    public string NewSignupsDelta { get; set; } = "+3.4%";
    public int DiscussionsDailyAvg { get; set; } = 94;
    public string Timeframe { get; set; } = "Today";
}

public sealed class DashboardTicketsQueueDto
{
    public int OpenCount { get; set; } = 12;
    public int InProgressCount { get; set; } = 6;
    public int WaitingCount { get; set; } = 4;
    public int ResolvedCount { get; set; } = 2;
    public List<DashboardRecentTicketDto> RecentTickets { get; set; } = new();
}

public sealed class DashboardRecentTicketDto
{
    public long TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = "MEDIUM";
    public string Campus { get; set; } = "HL";
    public string TimeAgo { get; set; } = "10m ago";
}

public sealed class AcademicOverviewDto
{
    public int CampusesCount { get; set; } = 5;
    public int MajorsCount { get; set; } = 32;
    public int CourseNodesCount { get; set; } = 186;
    public int MaterialsCount { get; set; } = 2480;
    public int DiscussionsCount { get; set; } = 4320;
    public int WorkflowsCount { get; set; } = 856;
}

public sealed class DashboardAuditLogDto
{
    public long AuditLogId { get; set; }
    public string Timestamp { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
}

public sealed class SystemStatusDto
{
    public string DatabaseUptime { get; set; } = "99.98%";
    public string ApiClusterLatency { get; set; } = "42ms Latency";
    public string SearchServiceStatus { get; set; } = "Optimal";
    public string CdnDeliveryUptime { get; set; } = "99.9% Uptime";
    public bool IsHealthy { get; set; } = true;
}

public sealed class CampusDistributionDto
{
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public int StudentsCount { get; set; }
    public int Percentage { get; set; }
}

public sealed class PendingTaskItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActionLabel { get; set; } = "Review";
    public string TargetUrl { get; set; } = "/tickets";
}
