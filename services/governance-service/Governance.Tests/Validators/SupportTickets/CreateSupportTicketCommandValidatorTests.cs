using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class CreateSupportTicketCommandValidatorTests
{
    private readonly CreateSupportTicketCommandValidator _validator = new();

    private static CreateSupportTicketCommand CreateValidCommand() => new()
    {
        SubmitterUserId = 101,
        Subject = "Cần hỗ trợ đăng ký môn học",
        Category = "ACADEMIC",
        Description = "Em gặp lỗi khi bấm đăng ký môn học trên hệ thống, màn hình báo timeout.",
        Priority = "NORMAL"
    };

    [Fact]
    public void Should_BeValid_When_AllFieldsAreValid()
    {
        var command = CreateValidCommand();
        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_HaveError_When_SubmitterUserIdIsInvalid(long userId)
    {
        var command = CreateValidCommand();
        command.SubmitterUserId = userId;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SubmitterUserId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Abcd")] // 4 chars, min is 5
    public void Should_HaveError_When_SubjectIsInvalid(string? subject)
    {
        var command = CreateValidCommand();
        command.Subject = subject!;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Subject");
    }

    [Fact]
    public void Should_HaveError_When_SubjectExceedsMaxLength()
    {
        var command = CreateValidCommand();
        command.Subject = new string('A', 301);

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Subject");
    }

    [Theory]
    [InlineData("Lỗi này có script <script>alert(1)</script>")]
    [InlineData("Lỗi hình ảnh <img src=x onerror=alert(1)>")]
    [InlineData("Lỗi chứa ký tự nguy hiểm @#$%^&*")]
    [InlineData(".......------")] // no meaningful letters/digits
    public void Should_HaveError_When_SubjectContainsProhibitedCharactersOrXss(string subject)
    {
        var command = CreateValidCommand();
        command.Subject = subject;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Subject");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("INVALID_CATEGORY")]
    [InlineData("HACK")]
    public void Should_HaveError_When_CategoryIsInvalid(string? category)
    {
        var command = CreateValidCommand();
        command.Category = category!;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Category");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Lỗi ngắn")] // Less than 20 chars
    public void Should_HaveError_When_DescriptionIsTooShortOrEmpty(string? description)
    {
        var command = CreateValidCommand();
        command.Description = description!;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Description");
    }

    [Fact]
    public void Should_HaveError_When_DescriptionExceedsMaxLength()
    {
        var command = CreateValidCommand();
        command.Description = new string('A', 5001);

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Description");
    }

    [Theory]
    [InlineData("Mô tả chứa script <script>bad()</script> nguy hiểm")]
    [InlineData("Mô tả chứa mã độc javascript:alert('xss')")]
    [InlineData("Mô tả chứa lệnh SQL DROP TABLE SupportTickets")]
    [InlineData("Mô tả chứa SQL injection ' OR 1=1; --")]
    public void Should_HaveError_When_DescriptionContainsXssOrSqlInjection(string description)
    {
        var command = CreateValidCommand();
        command.Description = description;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Description");
    }

    [Theory]
    [InlineData("URGENT")] // Student is NOT allowed to pick URGENT
    [InlineData("EMERGENCY")]
    [InlineData("INVALID")]
    public void Should_HaveError_When_StudentSpecifiesDisallowedPriority(string priority)
    {
        var command = CreateValidCommand();
        command.Priority = priority;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Priority");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("LOW")]
    [InlineData("NORMAL")]
    [InlineData("HIGH")]
    public void Should_BeValid_When_StudentSpecifiesAllowedPriority(string? priority)
    {
        var command = CreateValidCommand();
        command.Priority = priority;

        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }
}

