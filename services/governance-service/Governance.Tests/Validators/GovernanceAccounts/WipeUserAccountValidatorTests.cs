using FluentValidation.TestHelper;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Validators.GovernanceAccounts;

namespace Governance.Tests.Validators.GovernanceAccounts;

public sealed class WipeUserAccountValidatorTests
{
    private readonly WipeUserAccountValidator _validator = new();

    [Fact]
    public void Validate_Passes_WhenCommandIsValid()
    {
        var cmd = new WipeUserAccountCommand(2, 1, "GDPR erasure request");
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_Fails_WhenTargetAccountIdInvalid(long id)
    {
        var cmd = new WipeUserAccountCommand(id, 1, "Reason");
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.TargetAccountId);
    }

    [Fact]
    public void Validate_Fails_WhenReasonEmpty()
    {
        var cmd = new WipeUserAccountCommand(2, 1, "");
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Validate_Fails_WhenReasonTooLong()
    {
        var cmd = new WipeUserAccountCommand(2, 1, new string('x', 1001));
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Reason);
    }
}
