using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class CommentHandlerTests
{
    private readonly Mock<IQuestionRepository> _repo = new();

    private CommentCommandHandlers CreateHandlers() => new(_repo.Object, TimeProvider.System);

    [Fact]
    public async Task CreateComment_on_question_succeeds_when_open()
    {
        var handlers = CreateHandlers();
        var question = new Question { QuestionId = 1, AreCommentsLocked = false };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        Comment? savedComment = null;
        _repo.Setup(r => r.AddComment(It.IsAny<Comment>()))
             .Callback<Comment>(c => savedComment = c);
        _repo.Setup(r => r.SaveCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var request = new CreateCommentRequest("Great explanation!", IsAnonymous: false);
        var command = new CreateCommentCommand(77, 1, null, request);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(savedComment);
        Assert.Equal(77, savedComment!.AuthorUserId);
        Assert.Equal(1, savedComment.QuestionId);
        Assert.Equal("Great explanation!", savedComment.Body);
        Assert.Equal(77, result.AuthorUserId);
    }

    [Fact]
    public async Task CreateComment_on_question_throws_when_locked()
    {
        var handlers = CreateHandlers();
        var question = new Question { QuestionId = 1, AreCommentsLocked = true };

        _repo.Setup(r => r.FindQuestionAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(question);

        var request = new CreateCommentRequest("Nice", IsAnonymous: false);
        var command = new CreateCommentCommand(77, 1, null, request);

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            handlers.Handle(command, CancellationToken.None));

        Assert.Equal("DISCUSSION_LOCKED", ex.Code);
    }

    [Fact]
    public async Task CreateComment_on_answer_succeeds()
    {
        var handlers = CreateHandlers();
        var question = new Question { QuestionId = 10, AreCommentsLocked = false };
        var answer = new Answer { AnswerId = 20, QuestionId = 10, Question = question };

        _repo.Setup(r => r.FindAnswerAsync(20, It.IsAny<CancellationToken>()))
             .ReturnsAsync(answer);

        Comment? savedComment = null;
        _repo.Setup(r => r.AddComment(It.IsAny<Comment>()))
             .Callback<Comment>(c => savedComment = c);
        _repo.Setup(r => r.SaveCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var request = new CreateCommentRequest("I agree with this answer", IsAnonymous: true);
        var command = new CreateCommentCommand(88, null, 20, request);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(savedComment);
        Assert.Equal(20, savedComment!.AnswerId);
        Assert.Equal(10, savedComment.QuestionId);
        Assert.True(savedComment.IsAnonymous);
        Assert.Equal(88, result.AuthorUserId); // Creator sees their own ID
    }

    [Fact]
    public async Task UpdateComment_by_author_succeeds()
    {
        var handlers = CreateHandlers();
        var comment = new Comment
        {
            CommentId = 30,
            AuthorUserId = 88,
            Body = "Old comment"
        };

        _repo.Setup(r => r.FindCommentAsync(30, It.IsAny<CancellationToken>()))
             .ReturnsAsync(comment);
        _repo.Setup(r => r.SaveCommentAsync(comment, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var updateReq = new UpdateCommentRequest("Updated polite comment");
        var command = new UpdateCommentCommand(88, 30, updateReq, IsPrivileged: false);

        var result = await handlers.Handle(command, CancellationToken.None);

        Assert.Equal("Updated polite comment", comment.Body);
        _repo.Verify(r => r.SaveCommentAsync(comment, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteComment_by_author_soft_deletes()
    {
        var handlers = CreateHandlers();
        var comment = new Comment
        {
            CommentId = 30,
            AuthorUserId = 88,
            Body = "Comment to delete"
        };

        _repo.Setup(r => r.FindCommentAsync(30, It.IsAny<CancellationToken>()))
             .ReturnsAsync(comment);
        _repo.Setup(r => r.SaveCommentAsync(comment, It.IsAny<CancellationToken>()))
             .Returns(Task.CompletedTask);

        var command = new DeleteCommentCommand(88, 30, IsPrivileged: false);
        await handlers.Handle(command, CancellationToken.None);

        Assert.NotNull(comment.DeletedAt);
        _repo.Verify(r => r.SaveCommentAsync(comment, It.IsAny<CancellationToken>()), Times.Once);
    }
}
