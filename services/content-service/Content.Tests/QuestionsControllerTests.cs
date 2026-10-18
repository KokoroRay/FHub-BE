using System.Security.Claims;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class QuestionsControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    private QuestionsController CreateController(string? sub = "1", string role = "Student")
    {
        var controller = new QuestionsController(_mediator.Object);
        var claims = new List<Claim>();
        if (sub != null) claims.Add(new Claim("sub", sub));
        if (role != null) claims.Add(new Claim(ClaimTypes.Role, role));

        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
        return controller;
    }

    private static QuestionDetailDto SampleQuestionDetail => new(
        QuestionId: 10,
        AuthorUserId: 1,
        AuthorDisplayName: null,
        CourseId: 42,
        Title: "Sample Question Title",
        Body: "Sample Question Body text",
        IsAnonymous: false,
        IsPinned: false,
        AreCommentsLocked: false,
        Status: "OPEN",
        ViewCount: 1,
        AnswerCount: 0,
        CommentCount: 0,
        HasBestAnswer: false,
        BestAnswerId: null,
        ResolvedAt: null,
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow,
        SemanticTagIds: [1, 2]);

    private static AnswerDto SampleAnswer => new(
        AnswerId: 20,
        QuestionId: 10,
        AuthorUserId: 1,
        AuthorDisplayName: null,
        Body: "Sample answer",
        IsAnonymous: false,
        IsModeratorVerified: false,
        VerifiedByStaffId: null,
        VerifiedAt: null,
        Status: "PUBLISHED",
        IsBestAnswer: false,
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow,
        CommentsCount: 0);

    private static CommentDto SampleComment => new(
        CommentId: 30,
        QuestionId: 10,
        AnswerId: null,
        AuthorUserId: 1,
        AuthorDisplayName: null,
        ParentCommentId: null,
        Body: "Sample comment",
        IsAnonymous: false,
        Status: "PUBLISHED",
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow);

    [Fact]
    public async Task CreateQuestion_returns_created_at_action()
    {
        var controller = CreateController("1", "Student");
        var request = new CreateQuestionRequest("Sample Question Title", "Sample Question Body text", CourseId: 42);

        _mediator
            .Setup(m => m.Send(It.IsAny<CreateQuestionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleQuestionDetail);

        var actionResult = await controller.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult);
        Assert.Equal(201, createdResult.StatusCode);
        var envelope = Assert.IsType<ApiResponse<QuestionDetailDto>>(createdResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.QuestionId);
    }

    [Fact]
    public async Task CreateQuestion_without_sub_claim_throws_unauthorized()
    {
        var controller = CreateController(sub: null);
        var request = new CreateQuestionRequest("Sample Question Title", "Sample Question Body text");

        var ex = await Assert.ThrowsAsync<QuestionException>(() =>
            controller.Create(request, CancellationToken.None));

        Assert.Equal("UNAUTHORIZED", ex.Code);
    }

    [Fact]
    public async Task GetQuestion_returns_ok_with_dto()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<GetQuestionDetailQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleQuestionDetail);

        var actionResult = await controller.Get(10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<QuestionDetailDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.QuestionId);
    }

    [Fact]
    public async Task ListQuestions_returns_ok_with_page()
    {
        var controller = CreateController("1");
        var page = new QuestionPage([], 0, 1, 20);
        _mediator
            .Setup(m => m.Send(It.IsAny<GetQuestionsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);

        var actionResult = await controller.List(ct: CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<QuestionPage>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(0, envelope.Data?.TotalCount);
    }

    [Fact]
    public async Task UpdateQuestion_returns_ok_with_dto()
    {
        var controller = CreateController("1");
        var updateReq = new UpdateQuestionRequest("Updated Title", "Updated Body");
        _mediator
            .Setup(m => m.Send(It.IsAny<UpdateQuestionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleQuestionDetail);

        var actionResult = await controller.Update(10, updateReq, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<QuestionDetailDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.QuestionId);
    }

    [Fact]
    public async Task DeleteQuestion_returns_ok()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<DeleteQuestionCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var actionResult = await controller.Delete(10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<object>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal("Question post deleted successfully.", envelope.Message);
    }

    [Fact]
    public async Task CreateAnswer_returns_created()
    {
        var controller = CreateController("1");
        var request = new CreateAnswerRequest("My solution");
        _mediator
            .Setup(m => m.Send(It.IsAny<CreateAnswerCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleAnswer);

        var actionResult = await controller.CreateAnswer(10, request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedResult>(actionResult);
        Assert.Equal(201, createdResult.StatusCode);
        var envelope = Assert.IsType<ApiResponse<AnswerDto>>(createdResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(20, envelope.Data?.AnswerId);
    }

    [Fact]
    public async Task MarkBestAnswer_returns_ok_with_question_dto()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<MarkBestAnswerCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleQuestionDetail);

        var actionResult = await controller.MarkBestAnswer(10, 20, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<QuestionDetailDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.QuestionId);
    }

    [Fact]
    public async Task UnmarkBestAnswer_returns_ok_with_question_dto()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<UnmarkBestAnswerCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleQuestionDetail);

        var actionResult = await controller.UnmarkBestAnswer(10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<QuestionDetailDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.QuestionId);
    }

    [Fact]
    public async Task CreateQuestionComment_returns_created()
    {
        var controller = CreateController("1");
        var request = new CreateCommentRequest("Nice question");
        _mediator
            .Setup(m => m.Send(It.IsAny<CreateCommentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleComment);

        var actionResult = await controller.CreateComment(10, request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedResult>(actionResult);
        Assert.Equal(201, createdResult.StatusCode);
        var envelope = Assert.IsType<ApiResponse<CommentDto>>(createdResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(30, envelope.Data?.CommentId);
    }
}
