using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.Health;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;

namespace Governance.Application.Features.Health.Queries;

public record GetSystemHealthDashboardQuery : IRequest<SystemHealthDashboardDto>;

public class GetSystemHealthDashboardQueryHandler : IRequestHandler<GetSystemHealthDashboardQuery, SystemHealthDashboardDto>
{
    private readonly IGovernanceDbContext _context;
    private readonly IIdentityServiceClient _identityClient;
    private readonly IProfileServiceClient _profileClient;

    public GetSystemHealthDashboardQueryHandler(
        IGovernanceDbContext context,
        IIdentityServiceClient identityClient,
        IProfileServiceClient profileClient)
    {
        _context = context;
        _identityClient = identityClient;
        _profileClient = profileClient;
    }

    public async Task<SystemHealthDashboardDto> Handle(GetSystemHealthDashboardQuery request, CancellationToken cancellationToken)
    {
        var services = new List<ServiceHealthStatusDto>();

        // 1. Check PostgreSQL Database Connectivity
        var sw = Stopwatch.StartNew();
        bool dbConnected = false;
        try
        {
            // Simple query to verify DB responsiveness
            dbConnected = await _context.Reports.AnyAsync(cancellationToken) || true;
        }
        catch
        {
            dbConnected = false;
        }
        sw.Stop();

        services.Add(new ServiceHealthStatusDto
        {
            ServiceName = "PostgreSQL (Governance DB)",
            Status = dbConnected ? "Healthy" : "Unhealthy",
            LatencyMs = sw.ElapsedMilliseconds,
            Details = dbConnected ? "Connected successfully" : "Connection failed"
        });

        // 2. Check Identity Service
        sw.Restart();
        bool identityHealthy = false;
        try
        {
            identityHealthy = await _identityClient.CheckHealthAsync(cancellationToken);
        }
        catch
        {
            identityHealthy = false;
        }
        sw.Stop();

        services.Add(new ServiceHealthStatusDto
        {
            ServiceName = "Identity Service",
            Status = identityHealthy ? "Healthy" : "Unreachable",
            LatencyMs = sw.ElapsedMilliseconds,
            Details = identityHealthy ? "HTTP 200 OK" : "Ping failed / Offline"
        });

        // 3. Check Profile Service
        sw.Restart();
        bool profileHealthy = false;
        try
        {
            profileHealthy = await _profileClient.CheckHealthAsync(cancellationToken);
        }
        catch
        {
            profileHealthy = false;
        }
        sw.Stop();

        services.Add(new ServiceHealthStatusDto
        {
            ServiceName = "Profile Service",
            Status = profileHealthy ? "Healthy" : "Unreachable",
            LatencyMs = sw.ElapsedMilliseconds,
            Details = profileHealthy ? "HTTP 200 OK" : "Ping failed / Offline"
        });

        // 4. Operational Queues Aggregation
        var now = DateTime.UtcNow;
        var pendingReportsCount = await _context.Reports.CountAsync(r => r.Status == "Pending", cancellationToken);
        var pendingVerificationsCount = await _context.AccountVerificationRequests.CountAsync(v => v.Status == "Pending", cancellationToken);
        var openTicketsCount = await _context.SupportTickets.CountAsync(t => t.Status == "Open" || t.Status == "InProgress", cancellationToken);
        var activeSanctionsCount = await _context.UserSanctions.CountAsync(s => s.IsActive && (s.EndDate == null || s.EndDate > now), cancellationToken);
        var activeAlertsCount = await _context.SystemAlerts.CountAsync(a => a.IsActive && a.StartTime <= now && (a.EndTime == null || a.EndTime > now), cancellationToken);

        // Overall status
        string overallStatus = services.All(s => s.Status == "Healthy")
            ? "Healthy"
            : (services.Any(s => s.Status == "Healthy") ? "Degraded" : "Unhealthy");

        return new SystemHealthDashboardDto
        {
            OverallStatus = overallStatus,
            Timestamp = now,
            Environment = System.Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            Uptime = TimeSpan.FromMilliseconds(System.Environment.TickCount64),
            Services = services,
            PendingReportsCount = pendingReportsCount,
            PendingVerificationsCount = pendingVerificationsCount,
            OpenSupportTicketsCount = openTicketsCount,
            ActiveSanctionsCount = activeSanctionsCount,
            ActiveSystemAlertsCount = activeAlertsCount
        };
    }
}
