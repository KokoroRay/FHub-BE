using System;
using FluentValidation.TestHelper;
using Governance.Application.Features.Commands.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Application.Validators.Reports;
using Xunit;

namespace Governance.Tests.Validators.Reports;

public class ReportValidatorsTests
{
    private readonly GetReportsQueryValidator _queryValidator = new();
    private readonly ProcessContentReportValidator _commandValidator = new();

    [Theory]
    [InlineData(1, 20)]
    [InlineData(5, 50)]
    [InlineData(10, 100)]
    public void GetReportsQueryValidator_ValidInput_ShouldPass(int pageNumber, int pageSize)
    {
        var query = new GetReportsQuery(UserId: 1, PageNumber: pageNumber, PageSize: pageSize);
        var result = _queryValidator.TestValidate(query);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    public void GetReportsQueryValidator_InvalidPageNumber_ShouldFail(int pageNumber, int pageSize)
    {
        var query = new GetReportsQuery(UserId: 1, PageNumber: pageNumber, PageSize: pageSize);
        var result = _queryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.PageNumber);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 101)]
    public void GetReportsQueryValidator_InvalidPageSize_ShouldFail(int pageNumber, int pageSize)
    {
        var query = new GetReportsQuery(UserId: 1, PageNumber: pageNumber, PageSize: pageSize);
        var result = _queryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    [Theory]
    [InlineData("ACCEPTED", "Content verified as spam", "HIDE_CONTENT")]
    [InlineData("RESOLVED", "Content resolved by locking discussion", "LOCK_DISCUSSION")]
    [InlineData("REJECTED", "No violation found upon review", null)]
    [InlineData("ESCALATED", "Severe violation escalated to Admin", "ESCALATE")]
    public void ProcessContentReportValidator_ValidCommand_ShouldPass(string status, string note, string? actionType)
    {
        var command = new ProcessContentReportCommand(
            ReportId: 10,
            PerformedByStaffId: 2,
            Status: status,
            ResolutionNote: note,
            ActionType: actionType
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ProcessContentReportValidator_InvalidReportId_ShouldFail(long reportId)
    {
        var command = new ProcessContentReportCommand(
            ReportId: reportId,
            PerformedByStaffId: 2,
            Status: "ACCEPTED",
            ResolutionNote: "Valid note"
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ReportId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ProcessContentReportValidator_InvalidStaffId_ShouldFail(long staffId)
    {
        var command = new ProcessContentReportCommand(
            ReportId: 10,
            PerformedByStaffId: staffId,
            Status: "ACCEPTED",
            ResolutionNote: "Valid note"
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.PerformedByStaffId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("INVALID_STATUS")]
    [InlineData("PENDING")]
    public void ProcessContentReportValidator_InvalidStatus_ShouldFail(string status)
    {
        var command = new ProcessContentReportCommand(
            ReportId: 10,
            PerformedByStaffId: 2,
            Status: status,
            ResolutionNote: "Valid note"
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void ProcessContentReportValidator_EmptyResolutionNote_ShouldFail(string? note)
    {
        var command = new ProcessContentReportCommand(
            ReportId: 10,
            PerformedByStaffId: 2,
            Status: "ACCEPTED",
            ResolutionNote: note!
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ResolutionNote);
    }

    [Fact]
    public void ProcessContentReportValidator_InvalidActionType_ShouldFail()
    {
        var command = new ProcessContentReportCommand(
            ReportId: 10,
            PerformedByStaffId: 2,
            Status: "ACCEPTED",
            ResolutionNote: "Valid note",
            ActionType: "UNKNOWN_ACTION"
        );
        var result = _commandValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ActionType);
    }
}
