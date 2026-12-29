using FluentValidation.TestHelper;
using Identity.Application.Features.Commands.Auth.ProcessGoogleSsoLogin;
using Identity.Application.Features.Commands.Auth.ProcessLegacyEmailLogin;
using Identity.Application.Features.Commands.Auth.ProcessLegacyTwoFactor;
using Identity.Application.Features.Commands.Auth.ProcessLogoutSession;
using Identity.Application.Features.Commands.Auth.RegisterUser;
using Identity.Application.Features.Commands.Auth.RequestPasswordRecovery;
using Identity.Application.Features.Commands.Auth.ResetPassword;
using Identity.Application.Features.Queries.Auth.GetActiveSessionsAndDevices;
using Identity.Application.Validators;

namespace Identity.Tests.Validators;

public class ValidatorsTests
{
    [Fact]
    public void RegisterUserValidator_Tests()
    {
        var validator = new RegisterUserValidator();

        // 1. Missing fields
        var empty = new RegisterUserCommand("", "", "");
        var emptyRes = validator.TestValidate(empty);
        emptyRes.ShouldHaveValidationErrorFor(x => x.Email);
        emptyRes.ShouldHaveValidationErrorFor(x => x.Password);
        emptyRes.ShouldHaveValidationErrorFor(x => x.FullName);

        // 2. Invalid email format
        var invalidFormat = new RegisterUserCommand("not-an-email", "Password@123", "User");
        var invalidFormatRes = validator.TestValidate(invalidFormat);
        invalidFormatRes.ShouldHaveValidationErrorFor(x => x.Email);

        // 3. FPT email helper still rejects non-FPT and K18 Gmail when checked directly
        Assert.False(RegisterUserValidator.IsValidFptEmail("random.user@gmail.com"));
        Assert.False(RegisterUserValidator.IsValidFptEmail("TanLT.CE180370@gmail.com"));

        // 4. Valid FPT @fpt.edu.vn email
        var validFpt = new RegisterUserCommand("student@fpt.edu.vn", "Password@123", "Student");
        validator.TestValidate(validFpt).ShouldNotHaveAnyValidationErrors();

        // 5. Valid FE @fe.edu.vn email
        var validFe = new RegisterUserCommand("teacher@fe.edu.vn", "Password@123", "Teacher");
        validator.TestValidate(validFe).ShouldNotHaveAnyValidationErrors();

        // 6. Valid K19+ Gmail format
        var validK19 = new RegisterUserCommand("TanLT.CE190370@gmail.com", "Password@123", "Tan Le");
        validator.TestValidate(validK19).ShouldNotHaveAnyValidationErrors();
    }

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
