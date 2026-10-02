using FluentAssertions;
using Moq;
using Governance.Application.Features.AuditLogs.Queries.GetAuditLogById;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Domain.Interfaces;
using Xunit;

namespace Governance.UnitTests.Handlers;

public class GetAuditLogByIdQueryHandlerTests
{
    private readonly Mock<IAuditLogRepository> _auditLogRepoMock;
    private readonly GetAuditLogByIdQueryHandler _handler;

    public GetAuditLogByIdQueryHandlerTests()
    {
        _auditLogRepoMock = new Mock<IAuditLogRepository>();
        _handler = new GetAuditLogByIdQueryHandler(_auditLogRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingAuditLog_ShouldReturnDto()
    {
        // Arrange
        var log = new AuditLog
        {
            AuditLogId = 1,
            ActorAccountId = 5,
            ActionType = "UPDATE_USER_ROLE",
            EntityType = "User",
            EntityId = 100,
            OldValues = "{\"role\":\"USER\"}",
            NewValues = "{\"role\":\"ADMIN\"}",
            IpAddress = "127.0.0.1",
            UserAgent = "PostmanRuntime/7.32.3",
            CreatedAt = DateTime.UtcNow
        };

        _auditLogRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(log);

        // Act
        var result = await _handler.Handle(new GetAuditLogByIdQuery(1), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.AuditLogId.Should().Be(1);
        result.ActorAccountId.Should().Be(5);
        result.ActionType.Should().Be("UPDATE_USER_ROLE");
        result.EntityType.Should().Be("User");
    }

    [Fact]
    public async Task Handle_NonExistingAuditLog_ShouldThrowNotFoundException()
    {
        // Arrange
        _auditLogRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuditLog?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new GetAuditLogByIdQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");
    }
}
