using System.Text;
using FluentAssertions;
using Moq;
using Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;
using Governance.Domain.Entities;
using Governance.Domain.Interfaces;
using Xunit;

namespace Governance.UnitTests.Handlers;

public class ExportAuditLogsQueryHandlerTests
{
    private readonly Mock<IAuditLogRepository> _auditLogRepoMock;
    private readonly ExportAuditLogsQueryHandler _handler;

    public ExportAuditLogsQueryHandlerTests()
    {
        _auditLogRepoMock = new Mock<IAuditLogRepository>();
        _handler = new ExportAuditLogsQueryHandler(_auditLogRepoMock.Object);
    }

    [Fact]
    public async Task Handle_CsvFormat_ShouldReturnCsvFileDto()
    {
        // Arrange
        var query = new ExportAuditLogsQuery { Format = "csv", MaxRecords = 100 };
        var logs = new List<AuditLog>
        {
            new AuditLog
            {
                AuditLogId = 1,
                ActorAccountId = 2,
                ActionType = "DELETE_POST",
                EntityType = "Post",
                EntityId = 50,
                CreatedAt = DateTime.UtcNow
            }
        };

        _auditLogRepoMock.Setup(x => x.GetExportListAsync(null, null, null, null, null, null, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ContentType.Should().Be("text/csv");
        result.FileName.Should().StartWith("audit_logs_export_").And.EndWith(".csv");
        
        var content = Encoding.UTF8.GetString(result.FileContents);
        content.Should().Contain("AuditLogId,ActorAccountId,ActorRole,ActionType,EntityType");
        content.Should().Contain("DELETE_POST");
    }

    [Fact]
    public async Task Handle_JsonFormat_ShouldReturnJsonFileDto()
    {
        // Arrange
        var query = new ExportAuditLogsQuery { Format = "json", MaxRecords = 50 };
        var logs = new List<AuditLog>
        {
            new AuditLog
            {
                AuditLogId = 1,
                ActionType = "BAN_USER",
                EntityType = "Account",
                CreatedAt = DateTime.UtcNow
            }
        };

        _auditLogRepoMock.Setup(x => x.GetExportListAsync(null, null, null, null, null, null, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ContentType.Should().Be("application/json");
        result.FileName.Should().EndWith(".json");

        var content = Encoding.UTF8.GetString(result.FileContents);
        content.Should().Contain("\"actionType\": \"BAN_USER\"");
    }
}
