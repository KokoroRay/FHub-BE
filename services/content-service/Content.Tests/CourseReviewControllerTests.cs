using System.Security.Claims;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class CourseReviewControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    private CourseReviewsController CreateController(string? sub = "1", string role = "Student")
    {
        var controller = new CourseReviewsController(_mediator.Object);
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

    private static CourseReviewDto SampleDto => new(
        CourseReviewId: 10,
        AuthorUserId: 1,
        CourseId: 100,
        SemesterCode: "FALL2026",
        AcademicYear: 2026,
        OverallRating: 5,
        DifficultyRating: 4,
        WorkloadRating: 3,
        WorkloadHoursPerWeek: 12.0m,
        ReviewContent: "Great course",
        SurvivalTips: "Read the book",
        IsAnonymous: false,
        IsPinned: false,
        Status: "PUBLISHED",
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow,
        SemanticTagIds: [1, 2]);

    [Fact]
    public async Task Create_returns_created_at_action()
    {
        var controller = CreateController("1", "Student");
        var request = new CreateCourseReviewRequest(
            CourseId: 100,
            SemesterCode: "FALL2026",
            AcademicYear: 2026,
            OverallRating: 5,
            DifficultyRating: 4,
            WorkloadRating: 3);

        _mediator
            .Setup(m => m.Send(It.IsAny<CreateCourseReviewCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto);

        var actionResult = await controller.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult);
        Assert.Equal(201, createdResult.StatusCode);
        var envelope = Assert.IsType<ApiResponse<CourseReviewDto>>(createdResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.CourseReviewId);
    }

    [Fact]
    public async Task Create_without_sub_claim_throws_unauthorized()
    {
        var controller = CreateController(sub: null);
        var request = new CreateCourseReviewRequest(
            CourseId: 100,
            SemesterCode: "FALL2026",
            AcademicYear: 2026,
            OverallRating: 5,
            DifficultyRating: 4,
            WorkloadRating: 3);

        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            controller.Create(request, CancellationToken.None));

        Assert.Equal("UNAUTHORIZED", ex.Code);
    }

    [Fact]
    public async Task Get_returns_ok_with_dto()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<GetCourseReviewDetailQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto);

        var actionResult = await controller.Get(10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<CourseReviewDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.CourseReviewId);
    }

    [Fact]
    public async Task List_returns_ok_with_page()
    {
        var controller = CreateController("1");
        var page = new CourseReviewPage([], 0, 1, 20);
        _mediator
            .Setup(m => m.Send(It.IsAny<GetCourseReviewsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);

        var actionResult = await controller.List(ct: CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<CourseReviewPage>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(0, envelope.Data?.TotalCount);
    }

    [Fact]
    public async Task Update_returns_ok_with_dto()
    {
        var controller = CreateController("1");
        var updateReq = new UpdateCourseReviewRequest(5, 4, 3);
        _mediator
            .Setup(m => m.Send(It.IsAny<UpdateCourseReviewCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto);

        var actionResult = await controller.Update(10, updateReq, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<CourseReviewDto>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal(10, envelope.Data?.CourseReviewId);
    }

    [Fact]
    public async Task Delete_returns_ok()
    {
        var controller = CreateController("1");
        _mediator
            .Setup(m => m.Send(It.IsAny<DeleteCourseReviewCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var actionResult = await controller.Delete(10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<object>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal("Course review deleted successfully.", envelope.Message);
    }
}
