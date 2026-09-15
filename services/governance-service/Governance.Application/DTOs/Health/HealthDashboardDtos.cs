using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.Health;

public class SystemHealthDashboardDto
{
    public string OverallStatus { get; set; } = "Healthy"; // Healthy, Degraded, Unhealthy
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Environment { get; set; } = "Development";
    public TimeSpan Uptime { get; set; }

    // Service & Database Connectivity
    public List<ServiceHealthStatusDto> Services { get; set; } = new();

    // Operational Queues
    public int PendingReportsCount { get; set; }
    public int PendingVerificationsCount { get; set; }
    public int OpenSupportTicketsCount { get; set; }
    public int ActiveSanctionsCount { get; set; }
    public int ActiveSystemAlertsCount { get; set; }
}

public class ServiceHealthStatusDto
{
    public string ServiceName { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy"; // Healthy, Unhealthy, Unreachable
    public long LatencyMs { get; set; }
    public string? Details { get; set; }
}
