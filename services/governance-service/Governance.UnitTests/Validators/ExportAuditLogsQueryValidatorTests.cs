using FluentValidation.TestHelper;
using Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;
using Xunit;

namespace Governance.UnitTests.Validators;

public class ExportAuditLogsQueryValidatorTests
{
    private readonly ExportAuditLogsQueryValidator _validator;

    public ExportAuditLogsQueryValidatorTests()
    {
        _validator = new ExportAuditLogsQueryValidator();
    }

    [Fact]
    public void Validate_ValidQuery_ShouldNotHaveAnyErrors()
    {
        var query = new ExportAuditLogsQuery
        {
            Format = "csv",
            MaxRecords = 500
        };

        var result = _validator.TestValidate(query);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidFormat_ShouldHaveValidationError()
    {
        var query = new ExportAuditLogsQuery
        {
            Format = "pdf"
        };

        var result = _validator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.Format)
            .WithErrorMessage("Export format must be either 'csv' or 'json'.");
    }
}
