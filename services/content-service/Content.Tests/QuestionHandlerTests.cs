using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class QuestionHandlerTests
{
    private readonly Mock<IQuestionRepository> _repo = new();

    private QuestionCommandHandlers CreateCmdHandlers() => new(_repo.Object, TimeProvider.System);
    private QuestionQueryHandlers CreateQueryHandlers() => new(_repo.Object);

    [Fact]
    public async Task CreateQuestion_persists_and_returns_dto()
    {
        var handlers = CreateCmdHandlers();
        var request = new CreateQuestionRequest("How to use Clean Architecture?", "Please guide me step by step.", CourseId: 42, IsAnonymous: true, SemanticTagIds: [10, 20]);
        var command = new CreateQuestionCommand(100, request);

        Question? savedQuestion = null;
        _repo.Setup(r => r.AddQuestion(It.IsAny<Question>()))
             .Callback<Question>(q => savedQuestion = q);
        _repo.Setup(r => r.SaveQuestionAsync(It.IsAny<Question>(), It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(savedQuestion);
        Assert.Equal("How to use Clean Architecture?", savedQuestion!.Title);
        Assert.Equal(100, savedQuestion.AuthorUserId);
        Assert.True(savedQuestion.IsAnonymous);
        Assert.Equal(42, savedQuestion.CourseId);
        Assert.Equal(2, savedQuestion.ContentTags.Count);
        Assert.Equal(100, result.AuthorUserId); // Creator sees their own ID
    }

    [Fact]
    public async Task UpdateQuestion_by_author_succeeds()
    {
        var handlers = CreateCmdHandlers();
        var existing = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            Title = "Old Title",
            Body = "Old Body",
            Status = "OPEN"
        };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(existing);
        _repo.Setup(r => r.SaveQuestionAsync(existing, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var updateReq = new UpdateQuestionRequest("New Title", "New Body", CourseId: 99);
        var command = new UpdateQuestionCommand(100, 1, updateReq, IsPrivileged: false);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.Equal("New Title", existing.Title);
        Assert.Equal("New Body", existing.Body);
        Assert.Equal(99, existing.CourseId);
        _repo.Verify(r => r.SaveQuestionAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateQuestion_by_non_author_throws_forbidden()
    {
        var handlers = CreateCmdHandlers();
        var existing = new Question
        {
            QuestionId = 1,
            AuthorUserId = 100,
            Title = "Old Title",
            Body = "Old Body"
        };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(existing);

        var updateReq = new UpdateQuestionRequest("Hacked Title");
        var command = new UpdateQuestionCommand(999, 1, updateReq, IsPrivileged: false);

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
    }

    [Fact]
    public async Task DeleteQuestion_soft_deletes_when_author()
    {
        var handlers = CreateCmdHandlers();
        var existing = new Question
        {
            QuestionId = 5,
            AuthorUserId = 100,
            Title = "Delete me"
        };

        _repo.Setup(r => r.FindQuestionAsync(5, It.IsAny<CancellationToken>()))
             .ReturnsAsync(existing);
        _repo.Setup(r => r.SaveQuestionAsync(existing, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var command = new DeleteQuestionCommand(100, 5, IsPrivileged: false);

        await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(existing.DeletedAt);
        _repo.Verify(r => r.SaveQuestionAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetQuestionDetail_increments_views_and_masks_anonymous_for_others()
    {
        var queryHandlers = CreateQueryHandlers();
        var question = new Question
        {
            QuestionId = 10,
            AuthorUserId = 200,
            Title = "Anonymous Q",
            Body = "Secret body",
            IsAnonymous = true,
            ViewCount = 5
        };

        _repo.Setup(r => r.FindQuestionWithDetailsAsync(10, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);
        _repo.Setup(r => r.IncrementViewCountAsync(10, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        // Viewer is user 300 (not author, not privileged)
        var query = new GetQuestionDetailQuery(300, 10, IsPrivileged: false);
        var result = await queryHandlers.Handle(query, CancellationToken.None);

        Assert.Null(result.AuthorUserId);
        Assert.Equal("Sinh viên ẩn danh", result.AuthorDisplayName);
        Assert.Equal(6, result.ViewCount);
        _repo.Verify(r => r.IncrementViewCountAsync(10, It.IsAny<CancellationToken>()), Times.Once);
    }
}
