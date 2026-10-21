using Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;
using Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;
using Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.API.Controllers;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using Xunit;

namespace Taxonomy.UnitTests.Controllers;

public class MajorsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<MajorsController>> _loggerMock;
    private readonly MajorsController _controller;

    public MajorsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<MajorsController>>();
        _controller = new MajorsController(_mediatorMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Create_ValidRequest_ShouldReturnCreatedAtAction()
    {
        // Arrange
        var request = new CreateMajorRequest(
            MajorCode: "SE",
            MajorName: "Software Engineering",
            Description: "SE Major",
            IsActive: true
        );

        var expectedDto = new MajorDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "SE Major",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<CreateMajorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var result = await _controller.Create(request, CancellationToken.None);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(MajorsController.GetById));
        createdResult.RouteValues!["id"].Should().Be(1L);

        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<MajorDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Should().BeEquivalentTo(expectedDto);
    }

    [Fact]
    public async Task GetList_ValidQuery_ShouldReturnOkWithPagedResult()
    {
        // Arrange
        var pagedResult = PagedResult<MajorDto>.Create(
            new List<MajorDto>
            {
                new() { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true }
            },
            totalCount: 1,
            pageNumber: 1,
            pageSize: 20);

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetMajorsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetList("SE", true, 1, 20, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<MajorDto>>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data!.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetById_ExistingId_ShouldReturnOkWithMajorDetail()
    {
        // Arrange
        var detailDto = new MajorDetailDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetMajorByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetById(1, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<MajorDetailDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data!.MajorCode.Should().Be("SE");
    }

    [Fact]
    public async Task Update_ValidRequest_ShouldReturnOkWithUpdatedMajor()
    {
        // Arrange
        var request = new UpdateMajorRequest(
            MajorName: "Updated Software Engineering",
            Description: "Updated Desc",
            IsActive: true
        );

        var expectedDto = new MajorDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Updated Software Engineering",
            Description = "Updated Desc",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<UpdateMajorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var result = await _controller.Update(1, request, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<MajorDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data!.MajorName.Should().Be("Updated Software Engineering");
    }

    [Fact]
    public async Task Delete_ValidId_ShouldReturnOk()
    {
        // Arrange
        _mediatorMock.Setup(m => m.Send(It.IsAny<DeleteMajorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        apiResponse.Success.Should().BeTrue();
    }
    [Fact]
    public async Task GetByCode_ValidCode_ShouldReturnOkWithDetail()
    {
        // Arrange
        var detailDto = new MajorDetailDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "SE Desc",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetMajorByCodeQuery>(q => q.MajorCode == "SE"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetByCode("SE", CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<MajorDetailDto>>().Subject;
        apiResponse.Data.MajorCode.Should().Be("SE");
    }

    [Fact]
    public async Task AddCourseToSemester_ValidRequest_ShouldReturnOk()
    {
        // Arrange
        var request = new AddCourseToSemesterRequest(
            SemesterNumber: 3,
            CourseCode: "PRN211",
            CourseTitle: "Basic .NET",
            Credits: 3,
            Prerequisites: new List<string> { "PRF192" },
            IsMandatory: true
        );

        var detailDto = new MajorDetailDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<AddCourseToSemesterCommand>(cmd => cmd.MajorId == 1 && cmd.CourseCode == "PRN211"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.AddCourseToSemester(1, request, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<MajorDetailDto>>().Subject;
        apiResponse.Data.MajorId.Should().Be(1);
    }

    [Fact]
    public async Task RemoveCourseFromSemester_ValidRequest_ShouldReturnOk()
    {
        // Arrange
        var detailDto = new MajorDetailDto
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<RemoveCourseFromSemesterCommand>(cmd => cmd.MajorId == 1 && cmd.CourseCode == "PRN211"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.RemoveCourseFromSemester(1, "PRN211", 3, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<MajorDetailDto>>().Subject;
        apiResponse.Data.MajorId.Should().Be(1);
    }
}
