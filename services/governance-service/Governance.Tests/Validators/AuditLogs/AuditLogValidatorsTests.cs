using Governance.Application.Features.Queries.AuditLogs;
using Governance.Application.Validators.AuditLogs;
using Xunit;

namespace Governance.Tests.Validators.AuditLogs;

public sealed class AuditLogValidatorsTests
{
    [Fact]
    public void GetAuditLogsListValidator_ValidatesProperly()
    {
        var validator = new GetAuditLogsListValidator();

        // Valid
        var valid = new GetAuditLogsListQuery(PageNumber: 1, PageSize: 20);
        Assert.True(validator.Validate(valid).IsValid);

        // PageNumber < 1
        var badPage = new GetAuditLogsListQuery(PageNumber: 0, PageSize: 20);
        Assert.False(validator.Validate(badPage).IsValid);

        // PageSize > 100
        var badSize = new GetAuditLogsListQuery(PageNumber: 1, PageSize: 101);
        Assert.False(validator.Validate(badSize).IsValid);

        // FromUtc > ToUtc
        var badDates = new GetAuditLogsListQuery(
            FromUtc: DateTime.UtcNow,
            ToUtc: DateTime.UtcNow.AddDays(-1));
        Assert.False(validator.Validate(badDates).IsValid);
    }

    [Fact]
    public void GetAuditLogDetailValidator_ValidatesProperly()
    {
        var validator = new GetAuditLogDetailValidator();

        Assert.True(validator.Validate(new GetAuditLogDetailQuery(1)).IsValid);
        Assert.False(validator.Validate(new GetAuditLogDetailQuery(0)).IsValid);
        Assert.False(validator.Validate(new GetAuditLogDetailQuery(-5)).IsValid);
    }

    [Fact]
    public void ExportSystemLogsValidator_ValidatesProperly()
    {
        var validator = new ExportSystemLogsValidator();

        // Valid CSV and JSON
        Assert.True(validator.Validate(new ExportSystemLogsQuery("csv")).IsValid);
        Assert.True(validator.Validate(new ExportSystemLogsQuery("json")).IsValid);

        // Invalid format
        Assert.False(validator.Validate(new ExportSystemLogsQuery("xml")).IsValid);
        Assert.False(validator.Validate(new ExportSystemLogsQuery("")).IsValid);

        // MaxRecords boundary
        Assert.False(validator.Validate(new ExportSystemLogsQuery("csv", MaxRecords: 0)).IsValid);
        Assert.False(validator.Validate(new ExportSystemLogsQuery("csv", MaxRecords: 10001)).IsValid);

        // Invalid dates
        var badDates = new ExportSystemLogsQuery("csv",
            FromUtc: DateTime.UtcNow,
            ToUtc: DateTime.UtcNow.AddMinutes(-10));
        Assert.False(validator.Validate(badDates).IsValid);
    }
}
