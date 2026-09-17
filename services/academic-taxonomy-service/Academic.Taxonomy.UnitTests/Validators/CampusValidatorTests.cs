using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using FluentValidation.TestHelper;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Validators;

/// <summary>
/// Unit Tests cho CreateCampusCommandValidator và UpdateCampusCommandValidator.
/// Bao phủ: field bắt buộc, max length, alphanumeric format, whitespace, happy path.
/// </summary>
public class CampusValidatorTests
{
    private readonly CreateCampusCommandValidator _createValidator = new();
    private readonly UpdateCampusCommandValidator _updateValidator = new();

    // ====================================================================
    // CREATE — CampusCode
    // ====================================================================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_ShouldHaveError_WhenCampusCodeIsNullOrEmpty(string? code)
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand(code!, "Valid Name", null));
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Fact]
    public void Create_ShouldHaveError_WhenCampusCodeExceeds20Chars()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand(new string('A', 21), "Valid Name", null));
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Theory]
    [InlineData("FPT HCM")]   // có khoảng trắng
    [InlineData("FPT-HCM")]   // có dấu gạch ngang
    [InlineData("FPT_HCM")]   // có dấu gạch dưới
    [InlineData("FPT.HCM")]   // có dấu chấm
    public void Create_ShouldHaveError_WhenCampusCodeContainsSpecialCharacters(string code)
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand(code, "Valid Name", null));
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Theory]
    [InlineData("FPTHCM")]    // chữ hoa OK
    [InlineData("fpthcm")]    // chữ thường OK (handler sẽ ToUpper)
    [InlineData("FPT123")]    // chữ + số OK
    [InlineData("A")]         // 1 ký tự OK
    public void Create_ShouldNotHaveError_WhenCampusCodeIsAlphanumeric(string code)
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand(code, "Valid Name", null));
        result.ShouldNotHaveValidationErrorFor(c => c.CampusCode);
    }

    // ====================================================================
    // CREATE — CampusName
    // ====================================================================

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Create_ShouldHaveError_WhenCampusNameIsNullOrEmpty(string? name)
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHCM", name!, null));
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void Create_ShouldHaveError_WhenCampusNameIsWhitespaceOnly()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHCM", "   ", null));
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void Create_ShouldHaveError_WhenCampusNameExceeds150Chars()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHCM", new string('A', 151), null));
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    // ====================================================================
    // CREATE — Address
    // ====================================================================

    [Fact]
    public void Create_ShouldHaveError_WhenAddressExceeds300Chars()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHCM", "Valid Name", new string('A', 301)));
        result.ShouldHaveValidationErrorFor(c => c.Address);
    }

    [Fact]
    public void Create_ShouldNotHaveError_WhenAddressIsNull()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHCM", "Valid Name", null));
        result.ShouldNotHaveValidationErrorFor(c => c.Address);
    }

    // ====================================================================
    // CREATE — Happy Path
    // ====================================================================

    [Fact]
    public void Create_ShouldNotHaveAnyErrors_WhenCommandIsFullyValid()
    {
        var result = _createValidator.TestValidate(
            new CreateCampusCommand("FPTHCM", "FPT Ho Chi Minh", "Lô E2a-7, Đường D1, TP.HCM"));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Create_ShouldNotHaveAnyErrors_WhenAddressIsOmitted()
    {
        var result = _createValidator.TestValidate(new CreateCampusCommand("FPTHN", "FPT Ha Noi", null));
        result.ShouldNotHaveAnyValidationErrors();
    }

    // ====================================================================
    // UPDATE — CampusId
    // ====================================================================

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void Update_ShouldHaveError_WhenCampusIdIsZeroOrNegative(int id)
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(id, "CODE", "Valid Name", null, true));
        result.ShouldHaveValidationErrorFor(c => c.CampusId);
    }

    // ====================================================================
    // UPDATE — CampusCode
    // ====================================================================

    [Fact]
    public void Update_ShouldHaveError_WhenCampusCodeExceeds20Chars()
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(1, new string('A', 21), "Valid Name", null, true));
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Theory]
    [InlineData("INVALID CODE")]
    [InlineData("CODE-01")]
    public void Update_ShouldHaveError_WhenCampusCodeHasSpecialChars(string code)
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(1, code, "Valid Name", null, true));
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    // ====================================================================
    // UPDATE — CampusName
    // ====================================================================

    [Fact]
    public void Update_ShouldHaveError_WhenCampusNameExceeds150Chars()
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(1, "CODE", new string('A', 151), null, true));
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void Update_ShouldHaveError_WhenCampusNameIsWhitespaceOnly()
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(1, "CODE", "   ", null, true));
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    // ====================================================================
    // UPDATE — Address
    // ====================================================================

    [Fact]
    public void Update_ShouldHaveError_WhenAddressExceeds300Chars()
    {
        var result = _updateValidator.TestValidate(new UpdateCampusCommand(1, "CODE", "Valid Name", new string('A', 301), true));
        result.ShouldHaveValidationErrorFor(c => c.Address);
    }

    // ====================================================================
    // UPDATE — Happy Path
    // ====================================================================

    [Fact]
    public void Update_ShouldNotHaveAnyErrors_WhenCommandIsFullyValid()
    {
        var result = _updateValidator.TestValidate(
            new UpdateCampusCommand(1, "FPTHCM", "FPT Ho Chi Minh", "123 Nguyen Van Linh", true));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_ShouldNotHaveAnyErrors_WhenDeactivatingCampus()
    {
        var result = _updateValidator.TestValidate(
            new UpdateCampusCommand(5, "FPTDN", "FPT Da Nang", null, false));
        result.ShouldNotHaveAnyValidationErrors();
    }
}
