using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Application.Validators.Questions;
using Xunit;

namespace Content.Tests;

public sealed class QuestionValidationTests
{
    [Theory]
    [InlineData("", "Valid Body text here", false)]
    [InlineData("Hi", "Valid Body text here", false)]
    [InlineData("Valid Title Here", "", false)]
    [InlineData("Valid Title Here", "No", false)]
    [InlineData("<script>alert('xss')</script>", "Valid Body", false)]
    [InlineData("Valid Title Here", "Valid Body text here", true)]
    public void CreateQuestionRequestValidator_validates_input(string title, string body, bool expectedValid)
    {
        var validator = new CreateQuestionRequestValidator();
        var request = new CreateQuestionRequest(title, body);

        var result = validator.Validate(request);

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void CreateQuestionRequestValidator_checks_tag_count_and_uniqueness()
    {
        var validator = new CreateQuestionRequestValidator();
        var duplicateTagsReq = new CreateQuestionRequest("Valid Question Title", "Valid Question Body", SemanticTagIds: [1, 1, 2]);
        var result = validator.Validate(duplicateTagsReq);
        Assert.False(result.IsValid);

        var negativeTagsReq = new CreateQuestionRequest("Valid Question Title", "Valid Question Body", SemanticTagIds: [-1, 2]);
        var negResult = validator.Validate(negativeTagsReq);
        Assert.False(negResult.IsValid);

        var tooManyTagsReq = new CreateQuestionRequest("Valid Question Title", "Valid Question Body", SemanticTagIds: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]);
        var tooManyResult = validator.Validate(tooManyTagsReq);
        Assert.False(tooManyResult.IsValid);
    }

    [Fact]
    public void CreateQuestionCommandValidator_requires_positive_userId()
    {
        var validator = new CreateQuestionCommandValidator();
        var invalidCmd = new CreateQuestionCommand(0, new CreateQuestionRequest("Valid Title", "Valid Body"));
        Assert.False(validator.Validate(invalidCmd).IsValid);

        var validCmd = new CreateQuestionCommand(10, new CreateQuestionRequest("Valid Title", "Valid Body"));
        Assert.True(validator.Validate(validCmd).IsValid);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("Hi", false)]
    [InlineData("<script>bad()</script>", false)]
    [InlineData("This is a valid answer text with good explanation.", true)]
    public void CreateAnswerRequestValidator_validates_body(string body, bool expectedValid)
    {
        var validator = new CreateAnswerRequestValidator();
        var request = new CreateAnswerRequest(body);

        var result = validator.Validate(request);
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("<script>alert(1)</script>", false)]
    [InlineData("Great question, thanks for asking!", true)]
    public void CreateCommentRequestValidator_validates_body(string body, bool expectedValid)
    {
        var validator = new CreateCommentRequestValidator();
        var request = new CreateCommentRequest(body);

        var result = validator.Validate(request);
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void CreateCommentCommandValidator_requires_either_question_or_answer()
    {
        var validator = new CreateCommentCommandValidator();
        var noTargetCmd = new CreateCommentCommand(1, null, null, new CreateCommentRequest("Nice"));
        Assert.False(validator.Validate(noTargetCmd).IsValid);

        var questionCmd = new CreateCommentCommand(1, 100, null, new CreateCommentRequest("Nice"));
        Assert.True(validator.Validate(questionCmd).IsValid);

        var answerCmd = new CreateCommentCommand(1, null, 200, new CreateCommentRequest("Nice"));
        Assert.True(validator.Validate(answerCmd).IsValid);
    }

    [Fact]
    public void GetQuestionsListQueryValidator_validates_pages_and_sorting()
    {
        var validator = new GetQuestionsListQueryValidator();
        var invalidPage = new GetQuestionsListQuery(null, PageNumber: 0, PageSize: 20);
        Assert.False(validator.Validate(invalidPage).IsValid);

        var invalidSize = new GetQuestionsListQuery(null, PageNumber: 1, PageSize: 101);
        Assert.False(validator.Validate(invalidSize).IsValid);

        var invalidSort = new GetQuestionsListQuery(null, SortBy: "invalid_sort");
        Assert.False(validator.Validate(invalidSort).IsValid);

        var validQuery = new GetQuestionsListQuery(null, SortBy: "newest", PageNumber: 1, PageSize: 20);
        Assert.True(validator.Validate(validQuery).IsValid);
    }
}
