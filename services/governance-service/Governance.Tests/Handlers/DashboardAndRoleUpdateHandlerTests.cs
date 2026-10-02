using Moq;
using Governance.Application.DTOs.Dashboard;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Features.Queries.Dashboard;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Xunit;

namespace Governance.Tests.Handlers;

public class DashboardAndRoleUpdateHandlerTests
{
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock;
    private readonly Mock<IGovernanceActionRepository> _actionRepoMock;
    private readonly Mock<ISupportTicketRepository> _ticketRepoMock;
    private readonly Mock<IAuditLogRepository> _auditRepoMock;

    public DashboardAndRoleUpdateHandlerTests()
    {
        _accountRepoMock = new Mock<IGovernanceAccountRepository>();
        _actionRepoMock = new Mock<IGovernanceActionRepository>();
        _ticketRepoMock = new Mock<ISupportTicketRepository>();
        _auditRepoMock = new Mock<IAuditLogRepository>();
    }

    [Fact]
    public async Task UpdateGovernanceAccountRole_ValidModerator_UpdatesRoleAndRecordsAction()
    {
        // Arrange
        var target = new GovernanceAccount
        {
            GovernanceAccountId = 10,
            UserId = 100,
            GovernanceRole = "USER",
            IsActive = true
        };

        _accountRepoMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);

        var handler = new UpdateGovernanceAccountRoleHandler(_accountRepoMock.Object, _actionRepoMock.Object);
        var command = new UpdateGovernanceAccountRoleCommand(10, "COMMUNITYMODERATOR", 1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("COMMUNITYMODERATOR", result.GovernanceRole);
        _actionRepoMock.Verify(r => r.AddAsync(It.Is<GovernanceAction>(a => a.ActionType == "UPDATE_ROLE" && a.TargetAccountId == 10), It.IsAny<CancellationToken>()), Times.Once);
        _accountRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateGovernanceAccountRole_InvalidRole_ThrowsGovernanceValidationException()
    {
        // Arrange
        var handler = new UpdateGovernanceAccountRoleHandler(_accountRepoMock.Object, _actionRepoMock.Object);
        var command = new UpdateGovernanceAccountRoleCommand(10, "INVALID_ROLE", 1);

        // Act & Assert
        await Assert.ThrowsAsync<GovernanceValidationException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateGovernanceAccountRole_AccountNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _accountRepoMock
            .Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GovernanceAccount?)null);

        var handler = new UpdateGovernanceAccountRoleHandler(_accountRepoMock.Object, _actionRepoMock.Object);
        var command = new UpdateGovernanceAccountRoleCommand(999, "COMMUNITYMODERATOR", 1);

        // Act & Assert
        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task GetAdminDashboardStats_ReturnsAggregatedMetricsAndQueues()
    {
        // Arrange
        _accountRepoMock
            .Setup(r => r.GetPagedAsync(null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<GovernanceAccount>(), 500));

        _ticketRepoMock
            .Setup(r => r.GetPagedAsync(null, null, null, null, null, 1, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SupportTicket>(), 20));

        _ticketRepoMock
            .Setup(r => r.GetPagedAsync("OPEN", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SupportTicket>(), 8));

        _ticketRepoMock
            .Setup(r => r.GetPagedAsync("IN_PROGRESS", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SupportTicket>(), 5));

        _ticketRepoMock
            .Setup(r => r.GetPagedAsync("RESOLVED", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SupportTicket>(), 7));

        _auditRepoMock
            .Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<AuditLog>(), 50));

        var handler = new GetAdminDashboardStatsQueryHandler(
            _accountRepoMock.Object,
            _ticketRepoMock.Object,
            _auditRepoMock.Object);

        // Act
        var result = await handler.Handle(new GetAdminDashboardStatsQuery("Today"), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(500, result.TopStats.TotalUsers);
        Assert.Equal(20, result.TopStats.SupportTickets);
        Assert.Equal(8, result.TicketsQueue.OpenCount);
        Assert.Equal(5, result.TicketsQueue.InProgressCount);
        Assert.Equal(5, result.CampusDistribution.Count);
        Assert.True(result.SystemStatus.IsHealthy);
        Assert.Equal(5, result.AcademicOverview.CampusesCount);
        Assert.Equal(186, result.AcademicOverview.CourseNodesCount);
    }
}
