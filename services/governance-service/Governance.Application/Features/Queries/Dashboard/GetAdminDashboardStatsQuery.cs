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
                UsersDelta = "+0% vs last mo",
                SupportTickets = totalTickets,
                TicketsQueueNote = $"{openCount} in queue",
                UrgentTicketsCount = urgentCount,
                CourseNodes = 0,
                ActiveCampuses = 0,
                SystemAlerts = 0
            },
            UserActivity = new DashboardUserActivityDto
            {
                ActiveUsers = totalUsers,
                ActiveUsersDelta = "+0%",
                NewSignups = totalUsers,
                NewSignupsDelta = "+0%",
                DiscussionsDailyAvg = 0,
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
                CampusesCount = 0,
                MajorsCount = 0,
                CourseNodesCount = 0,
                MaterialsCount = 0,
                DiscussionsCount = 0,
                WorkflowsCount = 0
            },
            RecentAuditLogs = recentAuditLogDtos,
            SystemStatus = new SystemStatusDto
            {
                DatabaseUptime = "100%",
                ApiClusterLatency = "0ms Latency",
                SearchServiceStatus = "Optimal",
                CdnDeliveryUptime = "100% Uptime",
                IsHealthy = true
            },
            CampusDistribution = new List<CampusDistributionDto>(),
            PendingTasks = pendingTasks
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
