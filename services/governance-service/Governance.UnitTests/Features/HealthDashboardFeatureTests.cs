using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using Governance.Application.Features.Health.Queries;
using Governance.Application.Interfaces.Clients;
using Governance.Domain.Entities;
using Governance.UnitTests.Helpers;

namespace Governance.UnitTests.Features;

public class HealthDashboardFeatureTests
{
    private readonly Mock<IIdentityServiceClient> _identityClientMock = new();
    private readonly Mock<IProfileServiceClient> _profileClientMock = new();

    [Fact]
    public async Task GetSystemHealthDashboard_WhenAllHealthy_ShouldReturnHealthyStatusAndQueues()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();

        context.Reports.Add(new Report { Status = "Pending", TargetType = "Post", ReasonCategory = "Spam" });
        context.AccountVerificationRequests.Add(new AccountVerificationRequest { Status = "Pending", EvidenceUrl = "url", FullName = "Name" });
        context.SupportTickets.Add(new SupportTicket { Status = "Open", Title = "Bug", Description = "Desc", Category = "General" });
        context.UserSanctions.Add(new UserSanction { IsActive = true, SanctionType = "Mute", Reason = "Toxic" });
        context.SystemAlerts.Add(new SystemAlert { IsActive = true, Title = "Alert", Message = "Msg" });
        await context.SaveChangesAsync();

        _identityClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _profileClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var handler = new GetSystemHealthDashboardQueryHandler(context, _identityClientMock.Object, _profileClientMock.Object);

        // Act
        var result = await handler.Handle(new GetSystemHealthDashboardQuery(), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.OverallStatus.Should().Be("Healthy");
        result.PendingReportsCount.Should().Be(1);
        result.PendingVerificationsCount.Should().Be(1);
        result.OpenSupportTicketsCount.Should().Be(1);
        result.ActiveSanctionsCount.Should().Be(1);
        result.ActiveSystemAlertsCount.Should().Be(1);
        result.Services.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetSystemHealthDashboard_WhenServiceDown_ShouldReturnDegradedStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();

        _identityClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _profileClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var handler = new GetSystemHealthDashboardQueryHandler(context, _identityClientMock.Object, _profileClientMock.Object);

        // Act
        var result = await handler.Handle(new GetSystemHealthDashboardQuery(), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.OverallStatus.Should().Be("Degraded");
        result.Services.Should().Contain(s => s.ServiceName == "Identity Service" && s.Status == "Unreachable");
    }

    [Fact]
    public async Task GetSystemHealthDashboard_WhenClientThrowsException_ShouldHandleGracefully()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();

        _identityClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("Network timeout"));
        _profileClientMock.Setup(c => c.CheckHealthAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("Fatal error"));

        var handler = new GetSystemHealthDashboardQueryHandler(context, _identityClientMock.Object, _profileClientMock.Object);

        // Act
        var result = await handler.Handle(new GetSystemHealthDashboardQuery(), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Services.Should().Contain(s => s.ServiceName == "Identity Service" && s.Status == "Unreachable");
        result.Services.Should().Contain(s => s.ServiceName == "Profile Service" && s.Status == "Unreachable");
    }
}
