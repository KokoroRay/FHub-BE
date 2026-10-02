using FluentAssertions;
using Moq;
using Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;
using Governance.Domain.Entities;
using Governance.Domain.Interfaces;
using Xunit;

namespace Governance.UnitTests.Handlers;

public class GetAuditLogsListQueryHandlerTests
{
    private readonly Mock<IAuditLogRepository> _auditLogRepoMock;
    private readonly GetAuditLogsListQueryHandler _handler;

    public GetAuditLogsListQueryHandlerTests()
    {
        _auditLogRepoMock = new Mock<IAuditLogRepository>();
        _handler = new GetAuditLogsListQueryHandler(_auditLogRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidQuery_ShouldReturnPagedResult()
    {
        // Arrange
        var query = new GetAuditLogsListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            ActionType = "UPDATE_USER_ROLE"
        };

        var items = new List<AuditLog>
        {
            new AuditLog
            {
                AuditLogId = 1,
                ActorAccountId = 5,
                ActionType = "UPDATE_USER_ROLE",
                EntityType = "User",
                CreatedAt = DateTime.UtcNow
            }
        };

        _auditLogRepoMock.Setup(x => x.GetPagedListAsync(
                1, 10, null, null, "UPDATE_USER_ROLE", null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 1));

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(10);
    }
}
