using System;
using FluentAssertions;
using Xunit;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Validators;

namespace Governance.UnitTests.Validators;

public class ValidatorTests
{
    [Fact]
    public void ApplySanctionValidator_ValidInput_ShouldNotHaveErrors()
    {
        var validator = new ApplySanctionValidator();
        var request = new ApplySanctionRequest
        {
            SanctionType = "Mute",
            Reason = "Spamming",
            DurationDays = 7
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("InvalidType")]
    [InlineData("Kick")]
    public void ApplySanctionValidator_InvalidSanctionType_ShouldHaveError(string sanctionType)
    {
        var validator = new ApplySanctionValidator();
        var request = new ApplySanctionRequest
        {
            SanctionType = sanctionType,
            Reason = "Spamming"
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "SanctionType");
    }

    [Fact]
    public void ApplySanctionValidator_NegativeDuration_ShouldHaveError()
    {
        var validator = new ApplySanctionValidator();
        var request = new ApplySanctionRequest
        {
            SanctionType = "Suspend",
            Reason = "Violation",
            DurationDays = -5
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "DurationDays");
    }

    [Theory]
    [InlineData("Approve")]
    [InlineData("Reject")]
    public void ProcessVerificationValidator_ValidAction_ShouldNotHaveErrors(string action)
    {
        var validator = new ProcessVerificationValidator();
        var request = new ProcessVerificationRequest { Action = action, ReviewerNotes = "Checked" };

        var result = validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void ProcessVerificationValidator_InvalidAction_ShouldHaveError()
    {
        var validator = new ProcessVerificationValidator();
        var request = new ProcessVerificationRequest { Action = "Pending" };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Action");
    }

    [Fact]
    public void WipeUserDataValidator_MissingReason_ShouldHaveError()
    {
        var validator = new WipeUserDataValidator();
        var request = new WipeUserDataRequest
        {
            Reason = "",
            AdminPasswordConfirmation = "Secret"
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Reason");
    }

    [Fact]
    public void CreateSystemAlertValidator_ValidInput_ShouldNotHaveErrors()
    {
        var validator = new CreateSystemAlertValidator();
        var request = new CreateSystemAlertRequest
        {
            Title = "Maintenance",
            Message = "Server update at midnight",
            Severity = "Maintenance",
            BannerColor = "Orange",
            TargetAudience = "All",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(2)
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateSystemAlertValidator_EndTimeBeforeStartTime_ShouldHaveError()
    {
        var validator = new CreateSystemAlertValidator();
        var request = new CreateSystemAlertRequest
        {
            Title = "Invalid time alert",
            Message = "Message",
            Severity = "Info",
            BannerColor = "Blue",
            TargetAudience = "All",
            StartTime = DateTime.UtcNow.AddHours(2),
            EndTime = DateTime.UtcNow.AddHours(1)
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "EndTime");
    }
}
