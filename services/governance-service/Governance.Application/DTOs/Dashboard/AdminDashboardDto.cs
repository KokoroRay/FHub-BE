namespace Governance.Application.DTOs.Dashboard;

// DTO tổng hợp số liệu bảng điều khiển quản trị (KPI, hoạt động người dùng, hàng đợi phiếu hỗ trợ, nhật ký và trạng thái hệ thống).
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

// DTO các chỉ số KPI tổng quan phía trên bảng điều khiển.
public sealed class DashboardTopStatsDto
{
    public int TotalUsers { get; set; } = 0;
    public string UsersDelta { get; set; } = string.Empty;
    public int SupportTickets { get; set; } = 0;
    public string TicketsQueueNote { get; set; } = string.Empty;
    public int UrgentTicketsCount { get; set; } = 0;
    public int CourseNodes { get; set; } = 0;
    public int ActiveCampuses { get; set; } = 0;
    public int SystemAlerts { get; set; } = 0;
}

// DTO thống kê hoạt động người dùng trên bảng điều khiển.
public sealed class DashboardUserActivityDto
{
    public int ActiveUsers { get; set; } = 0;
    public string ActiveUsersDelta { get; set; } = string.Empty;
    public int NewSignups { get; set; } = 0;
    public string NewSignupsDelta { get; set; } = string.Empty;
    public int DiscussionsDailyAvg { get; set; } = 0;
    public string Timeframe { get; set; } = "Today";
}

// DTO tổng hợp hàng đợi phiếu hỗ trợ theo từng trạng thái.
public sealed class DashboardTicketsQueueDto
{
    public int OpenCount { get; set; } = 0;
    public int InProgressCount { get; set; } = 0;
    public int WaitingCount { get; set; } = 0;
    public int ResolvedCount { get; set; } = 0;
    public List<DashboardRecentTicketDto> RecentTickets { get; set; } = new();
}

// DTO tóm tắt một phiếu hỗ trợ gần đây hiển thị trên bảng điều khiển.
public sealed class DashboardRecentTicketDto
{
    public long TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = "MEDIUM";
    public string Campus { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

// DTO thống kê tổng quan dữ liệu học thuật (cơ sở, chuyên ngành, môn học, tài liệu, thảo luận).
public sealed class AcademicOverviewDto
{
    public int CampusesCount { get; set; } = 0;
    public int MajorsCount { get; set; } = 0;
    public int CourseNodesCount { get; set; } = 0;
    public int MaterialsCount { get; set; } = 0;
    public int DiscussionsCount { get; set; } = 0;
    public int WorkflowsCount { get; set; } = 0;
}

// DTO rút gọn một bản ghi nhật ký kiểm toán gần đây trên bảng điều khiển.
public sealed class DashboardAuditLogDto
{
    public long AuditLogId { get; set; }
    public string Timestamp { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
}

// DTO tình trạng vận hành hệ thống (CSDL, API, tìm kiếm, CDN).
public sealed class SystemStatusDto
{
    public string DatabaseUptime { get; set; } = "—";
    public string ApiClusterLatency { get; set; } = "—";
    public string SearchServiceStatus { get; set; } = "UNKNOWN";
    public string CdnDeliveryUptime { get; set; } = "—";
    public bool IsHealthy { get; set; } = false;
}

// DTO phân bố số lượng sinh viên theo từng cơ sở.
public sealed class CampusDistributionDto
{
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public int StudentsCount { get; set; }
    public int Percentage { get; set; }
}

// DTO mục công việc đang chờ xử lý trên bảng điều khiển quản trị.
public sealed class PendingTaskItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActionLabel { get; set; } = "Review";
    public string TargetUrl { get; set; } = "/tickets";
}
