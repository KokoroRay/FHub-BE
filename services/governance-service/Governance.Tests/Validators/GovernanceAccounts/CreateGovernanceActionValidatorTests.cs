using FluentValidation.TestHelper;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Validators.GovernanceAccounts;

namespace Governance.Tests.Validators.GovernanceAccounts;

public sealed class CreateGovernanceActionValidatorTests
{
    private readonly CreateGovernanceActionValidator _validator = new();

    [Fact]
    public void Validate_Passes_WhenCommandIsValid()
    {
        var cmd = new CreateGovernanceActionCommand(2, 1, "SUSPEND", "Cheating", null);
        var result = _validator.TestValidate(cmd);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_Fails_WhenTargetAccountIdInvalid(long id)
    {
        var cmd = new CreateGovernanceActionCommand(id, 1, "SUSPEND", "Reason", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.TargetAccountId);
    }

    [Fact]
    public void Validate_Fails_WhenActionTypeInvalid()
    {
        var cmd = new CreateGovernanceActionCommand(2, 1, "DELETE", "Reason", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.ActionType);
    }

    [Fact]
    public void Validate_Fails_WhenReasonEmpty()
    {
        var cmd = new CreateGovernanceActionCommand(2, 1, "MUTE", "", null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Validate_Fails_WhenReasonExceedsMaxLength()
    {
        var longReason = new string('x', 1001);
        var cmd = new CreateGovernanceActionCommand(2, 1, "MUTE", longReason, null);
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Validate_Fails_WhenExpiresAtInPast()
    {
        var cmd = new CreateGovernanceActionCommand(2, 1, "MUTE", "Reason", DateTime.UtcNow.AddDays(-1));
        _validator.TestValidate(cmd).ShouldHaveValidationErrorFor(x => x.ExpiresAt);
    }

    [Theory]
    [InlineData("SUSPEND")]
    [InlineData("MUTE")]
    [InlineData("WARN")]
    public void Validate_Passes_AllValidActionTypes(string actionType)
    {
        var cmd = new CreateGovernanceActionCommand(2, 1, actionType, "Valid reason", null);
        _validator.TestValidate(cmd).ShouldNotHaveAnyValidationErrors();
    }
}
