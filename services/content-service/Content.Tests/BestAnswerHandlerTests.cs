using Content.Application.Features.Commands.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class BestAnswerHandlerTests
{
    private readonly Mock<IQuestionRepository> _repo = new();

    private AnswerCommandHandlers CreateHandlers() => new(_repo.Object, TimeProvider.System);

    [Fact]
    public async Task MarkBestAnswer_by_author_sets_resolved_status()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            Status = "OPEN"
        };
        var answer = new Answer
        {
            AnswerId = 5,
            QuestionId = 1,
            AuthorUserId = 200,
            Body = "The perfect solution"
        };

        _repo.Setup(r => r.FindQuestionWithDetailsAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);
        _repo.Setup(r => r.FindAnswerAsync(5, It.IsAny<CancellationToken>()))
             .ReturnsAsync(answer);
        _repo.Setup(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var command = new MarkBestAnswerCommand(100, 1, 5, IsPrivileged: false);
        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.Equal(5, question.BestAnswerId);
        Assert.Equal("RESOLVED", question.Status);
        Assert.NotNull(question.ResolvedAt);
        Assert.True(result.HasBestAnswer);
        Assert.Equal(5, result.BestAnswerId);
        _repo.Verify(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkBestAnswer_by_non_author_throws_forbidden()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            Status = "OPEN"
        };

        _repo.Setup(r => r.FindQuestionWithDetailsAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        var command = new MarkBestAnswerCommand(999, 1, 5, IsPrivileged: false);
        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
    }

    [Fact]
    public async Task MarkBestAnswer_with_unrelated_answer_throws_not_found()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            Status = "OPEN"
        };
        var unrelatedAnswer = new Answer
        {
            AnswerId = 5,
            QuestionId = 99, // Different question!
            AuthorUserId = 200
        };

        _repo.Setup(r => r.FindQuestionWithDetailsAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);
        _repo.Setup(r => r.FindAnswerAsync(5, It.IsAny<CancellationToken>()))
             .ReturnsAsync(unrelatedAnswer);

        var command = new MarkBestAnswerCommand(100, 1, 5, IsPrivileged: false);
        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task UnmarkBestAnswer_by_author_reverts_to_open()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            BestAnswerId = 5,
            Status = "RESOLVED",
            ResolvedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.FindQuestionWithDetailsAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);
        _repo.Setup(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var command = new UnmarkBestAnswerCommand(100, 1, IsPrivileged: false);
        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.Null(question.BestAnswerId);
        Assert.Equal("OPEN", question.Status);
        Assert.Null(question.ResolvedAt);
        Assert.False(result.HasBestAnswer);
        Assert.Null(result.BestAnswerId);
        _repo.Verify(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()), Times.Once);
    }
}
