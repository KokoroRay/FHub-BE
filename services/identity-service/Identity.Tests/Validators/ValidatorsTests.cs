using FluentValidation.TestHelper;
using Identity.Application.Features.Commands.ProcessGoogleSsoLogin;
using Identity.Application.Features.Commands.ProcessLegacyEmailLogin;
using Identity.Application.Features.Commands.ProcessLegacyTwoFactor;
using Identity.Application.Features.Commands.ProcessLogoutSession;
using Identity.Application.Features.Commands.RequestPasswordRecovery;
using Identity.Application.Features.Commands.ResetPassword;
using Identity.Application.Features.Queries.GetActiveSessionsAndDevices;
using Identity.Application.Validators;

namespace Identity.Tests.Validators;

public class ValidatorsTests
{
    [Fact]
    public void ProcessLegacyEmailLoginValidator_Tests()
    {
        var validator = new ProcessLegacyEmailLoginValidator();

        var invalid = new ProcessLegacyEmailLoginCommand("", "123");
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);

        var valid = new ProcessLegacyEmailLoginCommand("user@fhub.com.vn", "Password@123");
        var validResult = validator.TestValidate(valid);
        validResult.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ProcessLegacyTwoFactorValidator_Tests()
    {
        var validator = new ProcessLegacyTwoFactorValidator();

        var invalid = new ProcessLegacyTwoFactorCommand("", "12345"); // 5 digits
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.TwoFactorToken);
        result.ShouldHaveValidationErrorFor(x => x.Code);

        var valid = new ProcessLegacyTwoFactorCommand("valid-token", "123456");
        var validResult = validator.TestValidate(valid);
        validResult.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ProcessGoogleSsoLoginValidator_Tests()
    {
        var validator = new ProcessGoogleSsoLoginValidator();

        var invalid = new ProcessGoogleSsoLoginCommand("");
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.IdToken);

        var valid = new ProcessGoogleSsoLoginCommand("google-id-token");
        var validResult = validator.TestValidate(valid);
        validResult.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ProcessLogoutSessionValidator_Tests()
    {
        var validator = new ProcessLogoutSessionValidator();

        var invalid = new ProcessLogoutSessionCommand(0, Array.Empty<string>());
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.CurrentUserId);

        var validSession = new ProcessLogoutSessionCommand(1, new[] { "Admin" }, SessionId: 10);
        validator.TestValidate(validSession).ShouldNotHaveAnyValidationErrors();

        var validAll = new ProcessLogoutSessionCommand(1, new[] { "Admin" }, LogoutAllDevices: true);
        validator.TestValidate(validAll).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RequestPasswordRecoveryValidator_Tests()
    {
        var validator = new RequestPasswordRecoveryValidator();

        var invalid = new RequestPasswordRecoveryCommand("not-an-email");
        validator.TestValidate(invalid).ShouldHaveValidationErrorFor(x => x.Email);

        var valid = new RequestPasswordRecoveryCommand("test@fhub.com.vn");
        validator.TestValidate(valid).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ResetPasswordValidator_Tests()
    {
        var validator = new ResetPasswordValidator();

        // Mismatched passwords and weak password
        var invalid = new ResetPasswordCommand("test@fhub.com.vn", "token", "weak", "mismatched");
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);

        // Valid strong password
        var valid = new ResetPasswordCommand("test@fhub.com.vn", "token", "StrongPassword@2026", "StrongPassword@2026");
        validator.TestValidate(valid).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GetActiveSessionsAndDevicesValidator_Tests()
    {
        var validator = new GetActiveSessionsAndDevicesValidator();

        var invalid = new GetActiveSessionsAndDevicesQuery(0, Array.Empty<string>(), PageNumber: 0, PageSize: 500);
        var result = validator.TestValidate(invalid);
        result.ShouldHaveValidationErrorFor(x => x.CurrentUserId);
        result.ShouldHaveValidationErrorFor(x => x.PageNumber);
        result.ShouldHaveValidationErrorFor(x => x.PageSize);

        var valid = new GetActiveSessionsAndDevicesQuery(1, new[] { "Admin" }, PageNumber: 1, PageSize: 20);
        validator.TestValidate(valid).ShouldNotHaveAnyValidationErrors();
    }
}
