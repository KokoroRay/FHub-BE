using System.Security.Claims;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class CommentsControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    private CommentsController CreateController(string? sub = "1", string role = "Student")
    {
        var controller = new CommentsController(_mediator.Object);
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

    private static CommentDto SampleComment => new(
        CommentId: 50,
        QuestionId: 10,
        AnswerId: 20,
        AuthorUserId: 1,
        AuthorDisplayName: null,
        ParentCommentId: null,
        Body: "Sample answer comment",
        IsAnonymous: false,
        Status: "PUBLISHED",
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow);

    [Fact]
    public async Task CreateAnswerComment_returns_created()
    {
        var controller = CreateController("1");
        var request = new CreateCommentRequest("Nice answer");

        _mediator
            .Setup(m => m.Send(It.IsAny<CreateCommentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleComment);

        var actionResult = await controller.CreateAnswerComment(20, request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedResult>(actionResult);
        Assert.Equal(201, createdResult.StatusCode);
        var envelope = Assert.IsType<ApiResponse<CommentDto>>(createdResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(50, envelope.Data?.CommentId);
    }

    [Fact]
    public async Task ListAnswerComments_returns_ok()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<GetCommentsByAnswerQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommentDto> { SampleComment });

        var actionResult = await controller.ListAnswerComments(20, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<IReadOnlyList<CommentDto>>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Single(envelope.Data!);
    }

    [Fact]
    public async Task UpdateComment_returns_ok()
    {
        var controller = CreateController("1");
        var updateReq = new UpdateCommentRequest("Updated comment text");

        _mediator
            .Setup(m => m.Send(It.IsAny<UpdateCommentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleComment);

        var actionResult = await controller.Update(50, updateReq, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<CommentDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(50, envelope.Data?.CommentId);
    }

    [Fact]
    public async Task DeleteComment_returns_ok()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<DeleteCommentCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var actionResult = await controller.Delete(50, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<object>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal("Comment deleted successfully.", envelope.Message);
    }
}
