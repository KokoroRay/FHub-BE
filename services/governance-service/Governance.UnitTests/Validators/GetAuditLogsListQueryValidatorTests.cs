using FluentValidation.TestHelper;
using Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;
using Xunit;

namespace Governance.UnitTests.Validators;

public class GetAuditLogsListQueryValidatorTests
{
    private readonly GetAuditLogsListQueryValidator _validator;

    public GetAuditLogsListQueryValidatorTests()
    {
        _validator = new GetAuditLogsListQueryValidator();
    }

    [Fact]
    public void Validate_ValidQuery_ShouldNotHaveAnyErrors()
    {
        var query = new GetAuditLogsListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            FromDate = DateTime.UtcNow.AddDays(-1),
            ToDate = DateTime.UtcNow
        };

        var result = _validator.TestValidate(query);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_InvalidDateRange_ShouldHaveValidationError()
    {
        var query = new GetAuditLogsListQuery
        {
            FromDate = DateTime.UtcNow,
            ToDate = DateTime.UtcNow.AddDays(-1)
        };

        var result = _validator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x)
            .WithErrorMessage("FromDate cannot be later than ToDate.");
    }
}
