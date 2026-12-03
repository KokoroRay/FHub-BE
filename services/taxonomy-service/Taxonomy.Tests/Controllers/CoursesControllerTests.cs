using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Taxonomy.API.Controllers;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Features.Queries.Courses;
using Xunit;

namespace Taxonomy.Tests.Controllers;

public class CoursesControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly CoursesController _controller;

    public CoursesControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _controller = new CoursesController(_mediatorMock.Object);

        var httpContext = new DefaultHttpContext();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    [Fact]
    public async Task GetCourses_WithStudentFilters_ShouldReturnOkWithCourses()
    {
        // Arrange
        var pagedResult = PagedResult<CourseDto>.Create(
            new List<CourseDto>
            {
                new CourseDto
                {
                    CourseId = 1,
                    CourseCode = "PRN211",
                    CourseName = "Cross-Platform .NET",
                    IsActive = true,
                    IsFollowing = true,
                    FollowersCount = 15,
                    Tags = new List<string> { "csharp", "dotnet" }
                }
            },
            1, 1, 20
        );

        _mediatorMock.Setup(m => m.Send(It.Is<GetCoursesQuery>(q =>
                q.SearchTerm == "PRN" &&
                q.CampusId == 1 &&
                q.MajorId == 2 &&
                q.SemesterNumber == 5 &&
                q.TagName == "dotnet"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetCourses(
            search: "PRN",
            campusId: 1,
            majorId: 2,
            semester: 5,
            tagId: null,
            tag: "dotnet",
            isActive: null,
            pageNumber: 1,
            pageSize: 20,
            cancellationToken: CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<CourseDto>>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Items.Should().HaveCount(1);
        apiResponse.Data.Items[0].CourseCode.Should().Be("PRN211");
        apiResponse.Data.Items[0].IsFollowing.Should().BeTrue();
        apiResponse.Data.Items[0].FollowersCount.Should().Be(15);
    }

    [Fact]
    public async Task GetCourses_WithAuthenticatedUser_ExtractsUserIdAndPassesToQuery()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("sub", "777"),
            new Claim(ClaimTypes.Role, "Student")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);

        var pagedResult = PagedResult<CourseDto>.Create(new List<CourseDto>(), 0, 1, 20);

        _mediatorMock.Setup(m => m.Send(It.Is<GetCoursesQuery>(q => q.CurrentUserId == 777), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetCourses(
            search: null,
            campusId: null,
            majorId: null,
            semester: null,
            tagId: null,
            tag: null,
            isActive: true,
            pageNumber: 1,
            pageSize: 20,
            cancellationToken: CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        _mediatorMock.Verify(m => m.Send(It.Is<GetCoursesQuery>(q => q.CurrentUserId == 777), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCourses_WithXUserIdHeaderFallback_DoesNotExtractUserIdWithoutJwt()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        _controller.ControllerContext.HttpContext.Request.Headers["X-User-Id"] = "888";

        var pagedResult = PagedResult<CourseDto>.Create(new List<CourseDto>(), 0, 1, 20);

        _mediatorMock.Setup(m => m.Send(It.Is<GetCoursesQuery>(q => q.CurrentUserId == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetCourses(
            search: null,
            campusId: null,
            majorId: null,
            semester: null,
            tagId: null,
            tag: null,
            isActive: true,
            pageNumber: 1,
            pageSize: 20,
            cancellationToken: CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        _mediatorMock.Verify(m => m.Send(It.Is<GetCoursesQuery>(q => q.CurrentUserId == null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCourseById_ShouldReturnOkWithCourseDetail()
    {
        // Arrange
        var detailDto = new CourseDetailDto
        {
            CourseId = 5,
            CourseCode = "SWP391",
            CourseName = "Software Development Project",
            CreditCount = 3,
            IsActive = true,
            IsFollowing = true,
            FollowersCount = 30,
            Tags = new List<string> { "project", "fullstack" },
            Curricula = new List<CourseCurriculumInfoDto>
            {
                new CourseCurriculumInfoDto
                {
                    CurriculumId = 1,
                    CurriculumCode = "SE_2024",
                    MajorCode = "SE",
                    SemesterNumber = 5,
                    IsRequired = true
                }
            }
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetCourseByIdQuery>(q => q.CourseId == 5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetCourseById(5, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<CourseDetailDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.CourseId.Should().Be(5);
        apiResponse.Data.CourseCode.Should().Be("SWP391");
        apiResponse.Data.IsFollowing.Should().BeTrue();
        apiResponse.Data.FollowersCount.Should().Be(30);
        apiResponse.Data.Tags.Should().Contain("project");
        apiResponse.Data.Curricula.Should().HaveCount(1);
    }

    [Fact]
    public async Task FollowCourse_AuthenticatedUser_ReturnsOkWithResponse()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim("sub", "999") }, "TestAuth"));

        var followResponse = new CourseFollowResponse
        {
            CourseId = 5,
            CourseCode = "SWP391",
            UserId = 999,
            IsFollowing = true,
            FollowersCount = 31,
            Message = "You are now following this Course Node."
        };

        _mediatorMock.Setup(m => m.Send(It.Is<FollowCourseCommand>(c => c.CourseId == 5 && c.UserId == 999), It.IsAny<CancellationToken>()))
            .ReturnsAsync(followResponse);

        // Act
        var result = await _controller.FollowCourse(5, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<CourseFollowResponse>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.IsFollowing.Should().BeTrue();
        apiResponse.Data.FollowersCount.Should().Be(31);
        apiResponse.Message.Should().Be("You are now following this Course Node.");
    }

    [Fact]
    public async Task FollowCourse_UnauthenticatedUser_ReturnsUnauthorized()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        _controller.ControllerContext.HttpContext.Request.Headers.Clear();

        // Act
        var result = await _controller.FollowCourse(5, CancellationToken.None);

        // Assert
        var unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        var apiResponse = unauthorizedResult.Value.Should().BeOfType<ApiResponse>().Subject;
        apiResponse.Success.Should().BeFalse();
    }

    [Fact]
    public async Task UnfollowCourse_AuthenticatedUser_ReturnsOkWithResponse()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim("sub", "999") }, "TestAuth"));

        var followResponse = new CourseFollowResponse
        {
            CourseId = 5,
            CourseCode = "SWP391",
            UserId = 999,
            IsFollowing = false,
            FollowersCount = 30,
            Message = "You have unfollowed this Course Node."
        };

        _mediatorMock.Setup(m => m.Send(It.Is<UnfollowCourseCommand>(c => c.CourseId == 5 && c.UserId == 999), It.IsAny<CancellationToken>()))
            .ReturnsAsync(followResponse);

        // Act
        var result = await _controller.UnfollowCourse(5, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<CourseFollowResponse>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.IsFollowing.Should().BeFalse();
        apiResponse.Data.FollowersCount.Should().Be(30);
        apiResponse.Message.Should().Be("You have unfollowed this Course Node.");
    }

    [Fact]
    public async Task UnfollowCourse_UnauthenticatedUser_ReturnsUnauthorized()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        _controller.ControllerContext.HttpContext.Request.Headers.Clear();

        // Act
        var result = await _controller.UnfollowCourse(5, CancellationToken.None);

        // Assert
        var unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        var apiResponse = unauthorizedResult.Value.Should().BeOfType<ApiResponse>().Subject;
        apiResponse.Success.Should().BeFalse();
    }
    [Fact]
    public async Task CreateCourse_ValidRequest_ReturnsCreatedAtAction()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.Request.Headers["X-User-Id"] = "1";
        var request = new CreateCourseRequest("PRN231", "Building Cross-Platform .NET Apps", "PRN231 Desc", 3);
        var courseDto = new CourseDto
        {
            CourseId = 50,
            CourseCode = "PRN231",
            CourseName = "Building Cross-Platform .NET Apps",
            Description = "PRN231 Desc",
            CreditCount = 3,
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.Is<CreateCourseCommand>(cmd => cmd.CourseCode == "PRN231"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseDto);

        // Act
        var result = await _controller.CreateCourse(request, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(CoursesController.GetCourseById));
        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<CourseDto>>().Subject;
        apiResponse.Data.CourseId.Should().Be(50);
        apiResponse.Data.CourseCode.Should().Be("PRN231");
    }

    [Fact]
    public async Task UpdateCourse_ValidRequest_ReturnsOk()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.Request.Headers["X-User-Id"] = "1";
        var request = new UpdateCourseRequest("PRN231", "Updated .NET Apps", "Updated Desc", 4, true);
        var courseDto = new CourseDto
        {
            CourseId = 50,
            CourseCode = "PRN231",
            CourseName = "Updated .NET Apps",
            Description = "Updated Desc",
            CreditCount = 4,
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.Is<UpdateCourseCommand>(cmd => cmd.CourseId == 50), It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseDto);

        // Act
        var result = await _controller.UpdateCourse(50, request, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<CourseDto>>().Subject;
        apiResponse.Data.CourseName.Should().Be("Updated .NET Apps");
        apiResponse.Data.CreditCount.Should().Be(4);
    }

    [Fact]
    public async Task DeleteCourse_ValidId_ReturnsOk()
    {
        // Arrange
        _controller.ControllerContext.HttpContext.Request.Headers["X-User-Id"] = "1";
        var deleteResponse = ApiResponse.Ok("Xóa môn học thành công.");

        _mediatorMock.Setup(m => m.Send(It.Is<DeleteCourseCommand>(cmd => cmd.CourseId == 50), It.IsAny<CancellationToken>()))
            .ReturnsAsync(deleteResponse);

        // Act
        var result = await _controller.DeleteCourse(50, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        apiResponse.Success.Should().BeTrue();
    }
}
