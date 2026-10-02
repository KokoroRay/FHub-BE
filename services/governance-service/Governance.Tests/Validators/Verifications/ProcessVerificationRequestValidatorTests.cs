using FluentValidation.TestHelper;
using Governance.Application.Features.Commands.Verifications;
using Governance.Application.Validators.Verifications;

namespace Governance.Tests.Validators.Verifications;

public sealed class ProcessVerificationRequestValidatorTests
{
    private readonly ProcessVerificationRequestValidator _validator = new();

    [Theory]
    [InlineData("APPROVED", null)]
    [InlineData("REJECTED", "Invalid document")]
    public void Validate_Passes_WhenCommandIsValid(string status, string? note)
    {
        var cmd = new ProcessVerificationRequestCommand(1, 5, status, note);
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_Fails_WhenStatusInvalid()
    {
        var cmd = new ProcessVerificationRequestCommand(1, 5, "PENDING", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Validate_Fails_WhenStatusEmpty()
    {
        var cmd = new ProcessVerificationRequestCommand(1, 5, "", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Validate_Fails_WhenRequestIdZero()
    {
        var cmd = new ProcessVerificationRequestCommand(0, 5, "APPROVED", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.ManualVerificationRequestId);
    }

    [Fact]
    public void Validate_Fails_WhenReviewerIdZero()
    {
        var cmd = new ProcessVerificationRequestCommand(1, 0, "APPROVED", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.ReviewerAccountId);
    }

    [Fact]
    public void Validate_Fails_WhenReviewNoteTooLong()
    {
        var cmd = new ProcessVerificationRequestCommand(1, 5, "APPROVED", new string('x', 1001));
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.ReviewNote);
    }
}
