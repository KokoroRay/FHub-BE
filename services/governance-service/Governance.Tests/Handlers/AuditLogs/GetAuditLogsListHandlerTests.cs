using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Features.Queries.AuditLogs;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.AuditLogs;

public sealed class GetAuditLogsListHandlerTests
{
    private readonly Mock<IAuditLogRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetAuditLogsListHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsPagedResult_WhenLogsExist()
    {
        // Arrange
        var logs = new List<AuditLog>
        {
            new()
            {
                AuditLogId = 1,
                ActionType = "UPDATE_ROLE",
                EntityType = "USER",
                EntityId = 10,
                ActorAccountId = 1,
                ActorAccount = new GovernanceAccount { GovernanceAccountId = 1, UserId = 100, GovernanceRole = "ADMIN" },
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                AuditLogId = 2,
                ActionType = "BAN_USER",
                EntityType = "USER",
                EntityId = 11,
                ActorAccountId = 1,
                ActorAccount = new GovernanceAccount { GovernanceAccountId = 1, UserId = 100, GovernanceRole = "ADMIN" },
                CreatedAt = DateTime.UtcNow.AddMinutes(-5)
            }
        };

        _repoMock.Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((logs, 2));

        var handler = CreateHandler();
        var query = new GetAuditLogsListQuery(PageNumber: 1, PageSize: 20);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(20, result.PageSize);
        Assert.Equal("UPDATE_ROLE", result.Items[0].ActionType);
        Assert.Equal(100, result.Items[0].ActorUserId);
        Assert.Equal("ADMIN", result.Items[0].ActorRole);
    }

    [Fact]
    public async Task Handle_ReturnsEmptyResult_WhenNoLogsExist()
    {
        // Arrange
        _repoMock.Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<AuditLog>(), 0));

        var handler = CreateHandler();
        var query = new GetAuditLogsListQuery(PageNumber: 1, PageSize: 20);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Handle_PassesFilterParametersToRepository()
    {
        // Arrange
        AuditLogFilterParameters? capturedParams = null;
        _repoMock.Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterParameters>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLogFilterParameters, CancellationToken>((p, _) => capturedParams = p)
            .ReturnsAsync((new List<AuditLog>(), 0));

        var from = DateTime.UtcNow.AddDays(-7);
        var to = DateTime.UtcNow;
        var query = new GetAuditLogsListQuery("CREATE", "POST", 5, from, to, "test", 2, 10);

        // Act
        await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(capturedParams);
        Assert.Equal("CREATE", capturedParams.ActionType);
        Assert.Equal("POST", capturedParams.EntityType);
        Assert.Equal(5, capturedParams.ActorAccountId);
        Assert.Equal(from, capturedParams.FromUtc);
        Assert.Equal(to, capturedParams.ToUtc);
        Assert.Equal("test", capturedParams.SearchTerm);
        Assert.Equal(2, capturedParams.PageNumber);
        Assert.Equal(10, capturedParams.PageSize);
    }
}
