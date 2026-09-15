using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Validators;

namespace Identity.UnitTests.Validators;

public class AuthValidatorsTests
{
    [Theory]
    [InlineData("valid@fpt.edu.vn", "ValidPass123!", true)]
    [InlineData("not-an-email", "ValidPass123!", false)]
    [InlineData("", "ValidPass123!", false)]
    [InlineData("valid@fpt.edu.vn", "12345", false)] // < 6 chars
    [InlineData("valid@fpt.edu.vn", "", false)]
    public void LoginValidator_ValidationRules_ShouldValidateCorrectly(string email, string password, bool expectedValid)
    {
        var validator = new LoginValidator();
        var request = new LoginRequest { Email = email, Password = password };

        var result = validator.Validate(request);
        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("some-google-jwt-token", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void GoogleLoginValidator_ValidationRules_ShouldValidateCorrectly(string idToken, bool expectedValid)
    {
        var validator = new GoogleLoginValidator();
        var request = new GoogleLoginRequest { IdToken = idToken };

        var result = validator.Validate(request);
        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("user@fpt.edu.vn", true)]
    [InlineData("invalid-email", false)]
    [InlineData("", false)]
    public void ForgotPasswordValidator_ValidationRules_ShouldValidateCorrectly(string email, bool expectedValid)
    {
        var validator = new ForgotPasswordValidator();
        var request = new ForgotPasswordRequest { Email = email };

        var result = validator.Validate(request);
        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("valid-token", "NewPassword123!", "NewPassword123!", true)]
    [InlineData("", "NewPassword123!", "NewPassword123!", false)] // Empty token
    [InlineData("valid-token", "short", "short", false)] // < 6 chars
    [InlineData("valid-token", "NewPassword123!", "MismatchPass!", false)] // Mismatch
    public void ResetPasswordValidator_ValidationRules_ShouldValidateCorrectly(string token, string newPass, string confirmPass, bool expectedValid)
    {
        var validator = new ResetPasswordValidator();
        var request = new ResetPasswordRequest
        {
            Token = token,
            NewPassword = newPass,
            ConfirmPassword = confirmPass
        };

        var result = validator.Validate(request);
        result.IsValid.Should().Be(expectedValid);
    }
}
