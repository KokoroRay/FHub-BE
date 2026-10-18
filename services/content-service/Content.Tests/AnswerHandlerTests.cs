using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class AnswerHandlerTests
{
    private readonly Mock<IQuestionRepository> _repo = new();

    private AnswerCommandHandlers CreateHandlers() => new(_repo.Object, TimeProvider.System);

    [Fact]
    public async Task CreateAnswer_creates_answer_when_discussion_open()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AreCommentsLocked = false,
            Status = "OPEN"
        };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        Answer? savedAnswer = null;
        _repo.Setup(r => r.AddAnswer(It.IsAny<Answer>()))
             .Callback<Answer>(a => savedAnswer = a);
        _repo.Setup(r => r.SaveAnswerAsync(It.IsAny<Answer>(), It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var request = new CreateAnswerRequest("Here is the solution to your issue.", IsAnonymous: false);
        var command = new CreateAnswerCommand(50, 1, request);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(savedAnswer);
        Assert.Equal(50, savedAnswer!.AuthorUserId);
        Assert.Equal(1, savedAnswer.QuestionId);
        Assert.Equal("Here is the solution to your issue.", savedAnswer.Body);
        Assert.Equal(50, result.AuthorUserId);
    }

    [Fact]
    public async Task CreateAnswer_throws_when_comments_are_locked()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AreCommentsLocked = true,
            Status = "OPEN"
        };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        var request = new CreateAnswerRequest("Try this solution", IsAnonymous: false);
        var command = new CreateAnswerCommand(50, 1, request);

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("DISCUSSION_LOCKED", ex.Code);
    }

    [Fact]
    public async Task CreateAnswer_throws_when_question_is_closed()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            AreCommentsLocked = false,
            Status = "CLOSED"
        };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        var request = new CreateAnswerRequest("Try this solution", IsAnonymous: false);
        var command = new CreateAnswerCommand(50, 1, request);

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("DISCUSSION_LOCKED", ex.Code);
    }

    [Fact]
    public async Task UpdateAnswer_by_author_succeeds()
    {
        var handlers = CreateHandlers();
        var question = new Question { QuestionId = 1, AreCommentsLocked = false };
        var answer = new Answer
        {
            AnswerId = 10,
            QuestionId = 1,
            AuthorUserId = 50,
            Body = "Old answer text",
            Question = question
        };

        _repo.Setup(r => r.FindAnswerAsync(10, It.IsAny<CancellationToken>()))
             .ReturnsAsync(answer);
        _repo.Setup(r => r.SaveAnswerAsync(answer, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var updateReq = new UpdateAnswerRequest("Updated clear explanation");
        var command = new UpdateAnswerCommand(50, 1, 10, updateReq, IsPrivileged: false);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.Equal("Updated clear explanation", answer.Body);
        _repo.Verify(r => r.SaveAnswerAsync(answer, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAnswer_by_non_author_throws_forbidden()
    {
        var handlers = CreateHandlers();
        var question = new Question { QuestionId = 1, AreCommentsLocked = false };
        var answer = new Answer
        {
            AnswerId = 10,
            QuestionId = 1,
            AuthorUserId = 50,
            Question = question
        };

        _repo.Setup(r => r.FindAnswerAsync(10, It.IsAny<CancellationToken>()))
             .ReturnsAsync(answer);

        var updateReq = new UpdateAnswerRequest("Updated text");
        var command = new UpdateAnswerCommand(999, 1, 10, updateReq, IsPrivileged: false);

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
    }

    [Fact]
    public async Task DeleteAnswer_resets_best_answer_on_question_if_it_was_best()
    {
        var handlers = CreateHandlers();
        var question = new Question
        {
            QuestionId = 1,
            BestAnswerId = 10,
            Status = "RESOLVED",
            ResolvedAt = DateTime.UtcNow
        };
        var answer = new Answer
        {
            AnswerId = 10,
            QuestionId = 1,
            AuthorUserId = 50,
            Question = question
        };

        _repo.Setup(r => r.FindAnswerAsync(10, It.IsAny<CancellationToken>()))
             .ReturnsAsync(answer);
        _repo.Setup(r => r.SaveAnswerAsync(answer, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var command = new DeleteAnswerCommand(50, 1, 10, IsPrivileged: false);
        await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(answer.DeletedAt);
        Assert.Null(question.BestAnswerId);
        Assert.Equal("OPEN", question.Status);
        Assert.Null(question.ResolvedAt);
        _repo.Verify(r => r.SaveQuestionAsync(question, It.IsAny<CancellationToken>()), Times.Once);
    }
}
