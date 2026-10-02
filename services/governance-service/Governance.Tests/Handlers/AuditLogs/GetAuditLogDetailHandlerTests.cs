using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Features.Queries.AuditLogs;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.AuditLogs;

public sealed class GetAuditLogDetailHandlerTests
{
    private readonly Mock<IAuditLogRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetAuditLogDetailHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsDetail_WhenAuditLogExists()
    {
        // Arrange
        var log = new AuditLog
        {
            AuditLogId = 42,
            ActionType = "UPDATE_CONFIG",
            EntityType = "SYSTEM",
            EntityId = null,
            OldValues = "{\"maintenance\": false}",
            NewValues = "{\"maintenance\": true}",
            IpAddress = "192.168.1.100",
            UserAgent = "Mozilla/5.0 PostmanRuntime/7.40.0",
            ActorAccountId = 3,
            ActorAccount = new GovernanceAccount
            {
                GovernanceAccountId = 3,
                UserId = 88,
                GovernanceRole = "ADMIN"
            },
            CreatedAt = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc)
        };

        _repoMock.Setup(r => r.GetByIdWithActorAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(log);

        var handler = CreateHandler();
        var query = new GetAuditLogDetailQuery(42);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(42, result.AuditLogId);
        Assert.Equal("UPDATE_CONFIG", result.ActionType);
        Assert.Equal("SYSTEM", result.EntityType);
        Assert.Equal("{\"maintenance\": false}", result.OldValues);
        Assert.Equal("{\"maintenance\": true}", result.NewValues);
        Assert.Equal("192.168.1.100", result.IpAddress);
        Assert.Equal("Mozilla/5.0 PostmanRuntime/7.40.0", result.UserAgent);
        Assert.Equal(3, result.ActorAccountId);
        Assert.Equal(88, result.ActorUserId);
        Assert.Equal("ADMIN", result.ActorRole);
    }

    [Fact]
    public async Task Handle_ThrowsAuditLogNotFoundException_WhenAuditLogDoesNotExist()
    {
        // Arrange
        _repoMock.Setup(r => r.GetByIdWithActorAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuditLog?)null);

        var handler = CreateHandler();
        var query = new GetAuditLogDetailQuery(999);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<AuditLogNotFoundException>(
            () => handler.Handle(query, CancellationToken.None));

        Assert.Contains("999", ex.Message);
    }
}
