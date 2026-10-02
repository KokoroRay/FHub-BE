using System.Text;
using System.Text.Json;
using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Features.Queries.AuditLogs;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.AuditLogs;

public sealed class ExportSystemLogsHandlerTests
{
    private readonly Mock<IAuditLogRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private ExportSystemLogsHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ExportsCsv_WithValidUtf8BomAndHeaders()
    {
        // Arrange
        var logs = new List<AuditLog>
        {
            new()
            {
                AuditLogId = 1,
                ActionType = "DELETE_USER",
                EntityType = "USER",
                EntityId = 5,
                ActorAccountId = 2,
                ActorAccount = new GovernanceAccount { GovernanceAccountId = 2, UserId = 99, GovernanceRole = "ADMIN" },
                OldValues = "{\"username\": \"testuser\"}",
                NewValues = null,
                IpAddress = "10.0.0.1",
                UserAgent = "TestAgent",
                CreatedAt = new DateTime(2026, 10, 2, 8, 30, 0, DateTimeKind.Utc)
            }
        };

        _repoMock.Setup(r => r.GetForExportAsync(It.IsAny<AuditLogExportParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        var query = new ExportSystemLogsQuery(Format: "csv");

        // Act
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("text/csv; charset=utf-8", result.ContentType);
        Assert.StartsWith("audit_logs_", result.FileName);
        Assert.EndsWith(".csv", result.FileName);
        Assert.Equal(1, result.RecordCount);

        // Check UTF-8 BOM
        Assert.True(result.FileBytes.Length >= 3);
        Assert.Equal(0xEF, result.FileBytes[0]);
        Assert.Equal(0xBB, result.FileBytes[1]);
        Assert.Equal(0xBF, result.FileBytes[2]);

        var csvText = Encoding.UTF8.GetString(result.FileBytes, 3, result.FileBytes.Length - 3);
        Assert.Contains("AuditLogId,CreatedAt,ActorAccountId,ActorUserId,ActorRole,ActionType,EntityType,EntityId,IpAddress,OldValues,NewValues,UserAgent", csvText);
        Assert.Contains("DELETE_USER", csvText);
        Assert.Contains("ADMIN", csvText);
    }

    [Fact]
    public async Task Handle_EscapesSpecialCharactersInCsvProperly()
    {
        // Arrange
        var logs = new List<AuditLog>
        {
            new()
            {
                AuditLogId = 2,
                ActionType = "UPDATE_NOTE",
                EntityType = "REPORT",
                OldValues = "Note with, comma and \"quotes\" and\nnewline",
                CreatedAt = DateTime.UtcNow
            }
        };

        _repoMock.Setup(r => r.GetForExportAsync(It.IsAny<AuditLogExportParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        var query = new ExportSystemLogsQuery(Format: "csv");

        // Act
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        var csvText = Encoding.UTF8.GetString(result.FileBytes);
        Assert.Contains("\"Note with, comma and \"\"quotes\"\" and\nnewline\"", csvText);
    }

    [Fact]
    public async Task Handle_ExportsJson_WithIndentedFormatting()
    {
        // Arrange
        var logs = new List<AuditLog>
        {
            new()
            {
                AuditLogId = 10,
                ActionType = "LOGIN_FAILED",
                EntityType = "AUTH",
                IpAddress = "127.0.0.1",
                CreatedAt = DateTime.UtcNow
            }
        };

        _repoMock.Setup(r => r.GetForExportAsync(It.IsAny<AuditLogExportParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        var query = new ExportSystemLogsQuery(Format: "json");

        // Act
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("application/json; charset=utf-8", result.ContentType);
        Assert.EndsWith(".json", result.FileName);
        Assert.Equal(1, result.RecordCount);

        var jsonString = Encoding.UTF8.GetString(result.FileBytes);
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;
        Assert.Equal(JsonValueKind.Array, root.ValueKind);
        Assert.Equal(1, root.GetArrayLength());
        Assert.Equal("LOGIN_FAILED", root[0].GetProperty("actionType").GetString());
    }

    [Fact]
    public async Task Handle_PassesFilterParametersToRepository()
    {
        // Arrange
        AuditLogExportParameters? captured = null;
        _repoMock.Setup(r => r.GetForExportAsync(It.IsAny<AuditLogExportParameters>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLogExportParameters, CancellationToken>((p, _) => captured = p)
            .ReturnsAsync(new List<AuditLog>());

        var from = DateTime.UtcNow.AddDays(-3);
        var to = DateTime.UtcNow;
        var query = new ExportSystemLogsQuery("csv", "BAN", "USER", 7, from, to, 500);

        // Act
        await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(captured);
        Assert.Equal("BAN", captured.ActionType);
        Assert.Equal("USER", captured.EntityType);
        Assert.Equal(7, captured.ActorAccountId);
        Assert.Equal(from, captured.FromUtc);
        Assert.Equal(to, captured.ToUtc);
        Assert.Equal(500, captured.MaxRecords);
    }
}
