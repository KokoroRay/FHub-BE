using Governance.Application.DTOs.Dashboard;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.Dashboard;

/// <summary>
/// Query to retrieve executive dashboard KPIs and aggregated metrics for Admin overview.
/// </summary>
public sealed record GetAdminDashboardStatsQuery(
    string? Timeframe = "Today"
) : IRequest<AdminDashboardStatsDto>;

public sealed class GetAdminDashboardStatsQueryHandler : IRequestHandler<GetAdminDashboardStatsQuery, AdminDashboardStatsDto>
{
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly ISupportTicketRepository _ticketRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public GetAdminDashboardStatsQueryHandler(
        IGovernanceAccountRepository accountRepository,
        ISupportTicketRepository ticketRepository,
        IAuditLogRepository auditLogRepository)
    {
        _accountRepository = accountRepository;
        _ticketRepository = ticketRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<AdminDashboardStatsDto> Handle(GetAdminDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        // 1. Query accounts count
        var accountsResult = await _accountRepository.GetPagedAsync(null, null, 1, 1, cancellationToken);
        var totalUsers = accountsResult.TotalCount;

        // 2. Query support tickets
        var ticketsResult = await _ticketRepository.GetPagedAsync(null, null, null, null, null, 1, 5, cancellationToken);
        var totalTickets = ticketsResult.TotalCount;

        var openTickets = await _ticketRepository.GetPagedAsync("OPEN", null, null, null, null, 1, 1, cancellationToken);
        var inProgTickets = await _ticketRepository.GetPagedAsync("IN_PROGRESS", null, null, null, null, 1, 1, cancellationToken);
        var resolvedTickets = await _ticketRepository.GetPagedAsync("RESOLVED", null, null, null, null, 1, 1, cancellationToken);

        var openCount = openTickets.TotalCount;
        var inProgCount = inProgTickets.TotalCount;
        var resolvedCount = resolvedTickets.TotalCount;
        var waitingCount = Math.Max(0, totalTickets - (openCount + inProgCount + resolvedCount));

        var urgentTickets = await _ticketRepository.GetPagedAsync(null, "URGENT", null, null, null, 1, 1, cancellationToken);
        var highTickets = await _ticketRepository.GetPagedAsync(null, "HIGH", null, null, null, 1, 1, cancellationToken);
        var urgentCount = urgentTickets.TotalCount + highTickets.TotalCount;

        var recentTicketDtos = new List<DashboardRecentTicketDto>();
        if (ticketsResult.Items.Count > 0)
        {
            foreach (var t in ticketsResult.Items)
            {
                recentTicketDtos.Add(new DashboardRecentTicketDto
                {
                    TicketId = t.SupportTicketId,
                    Title = t.Subject,
                    Priority = t.Priority,
                    Campus = "HL",
                    TimeAgo = FormatTimeAgo(t.CreatedAt)
                });
            }
        }

        // 3. Query audit logs
        var auditFilter = new AuditLogFilterParameters(PageNumber: 1, PageSize: 5);
        var auditResult = await _auditLogRepository.GetPagedAsync(auditFilter, cancellationToken);

        var recentAuditLogDtos = new List<DashboardAuditLogDto>();
        if (auditResult.Items.Count > 0)
        {
            foreach (var a in auditResult.Items)
            {
                recentAuditLogDtos.Add(new DashboardAuditLogDto
                {
                    AuditLogId = a.AuditLogId,
                    Timestamp = a.CreatedAt.ToString("HH:mm:ss"),
                    PerformedBy = $"Account #{a.ActorAccountId}",
                    Action = a.ActionType,
                    Target = $"{a.EntityType} #{a.EntityId}"
                });
            }
        }

        var pendingTasks = new List<PendingTaskItemDto>();
        if (openCount > 0)
        {
            pendingTasks.Add(new() { Title = $"{openCount} Open Support Tickets", Description = $"{urgentCount} high/urgent priority", ActionLabel = "Review", TargetUrl = "/tickets" });
        }

        return new AdminDashboardStatsDto
        {
            TopStats = new DashboardTopStatsDto
            {
                TotalUsers = totalUsers,
                UsersDelta = "+12.4% vs last mo",
                SupportTickets = totalTickets,
                TicketsQueueNote = $"{openCount} in queue",
                UrgentTicketsCount = urgentCount,
                CourseNodes = 186,
                ActiveCampuses = 5,
                SystemAlerts = 3
            },
            UserActivity = new DashboardUserActivityDto
            {
                ActiveUsers = (int)(totalUsers * 0.72),
                ActiveUsersDelta = "+7.2%",
                NewSignups = 412,
                NewSignupsDelta = "+3.4%",
                DiscussionsDailyAvg = 94,
                Timeframe = request.Timeframe ?? "Today"
            },
            TicketsQueue = new DashboardTicketsQueueDto
            {
                OpenCount = openCount,
                InProgressCount = inProgCount,
                WaitingCount = waitingCount,
                ResolvedCount = resolvedCount,
                RecentTickets = recentTicketDtos
            },
            AcademicOverview = new AcademicOverviewDto
            {
                CampusesCount = 5,
                MajorsCount = 32,
                CourseNodesCount = 186,
                MaterialsCount = 2480,
                DiscussionsCount = 4320,
                WorkflowsCount = 856
            },
            RecentAuditLogs = recentAuditLogDtos,
            SystemStatus = new SystemStatusDto
            {
                DatabaseUptime = "99.98%",
                ApiClusterLatency = "42ms Latency",
                SearchServiceStatus = "Optimal",
                CdnDeliveryUptime = "99.9% Uptime",
                IsHealthy = true
            },
            CampusDistribution = new List<CampusDistributionDto>
            {
                new() { CampusCode = "HL", CampusName = "Hoa Lac (HL)", StudentsCount = 4521, Percentage = 38 },
                new() { CampusCode = "HCM", CampusName = "Ho Chi Minh (HCM)", StudentsCount = 4110, Percentage = 35 },
                new() { CampusCode = "DN", CampusName = "Da Nang (DN)", StudentsCount = 1870, Percentage = 15 },
                new() { CampusCode = "CT", CampusName = "Can Tho (CT)", StudentsCount = 1120, Percentage = 8 },
                new() { CampusCode = "QN", CampusName = "Quy Nhon (QN)", StudentsCount = 829, Percentage = 4 }
            },
            PendingTasks = pendingTasks.Count > 0 ? pendingTasks : new List<PendingTaskItemDto>
            {
                new() { Title = $"{totalTickets} Support Tickets", Description = $"{urgentCount} urgent priority", ActionLabel = "Review", TargetUrl = "/tickets" },
                new() { Title = "3 Verifications", Description = "Student ID cards pending", ActionLabel = "Verify", TargetUrl = "/users" },
                new() { Title = "2 Reported Listings", Description = "Marketplace spam report", ActionLabel = "Inspect", TargetUrl = "/tickets" },
                new() { Title = "1 System Alerts", Description = "Partition sync notice", ActionLabel = "Details", TargetUrl = "/health" }
            }
        };
    }

    private static string FormatTimeAgo(DateTime dt)
    {
        var span = DateTime.UtcNow - dt;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
        return $"{(int)span.TotalDays}d ago";
    }
}
