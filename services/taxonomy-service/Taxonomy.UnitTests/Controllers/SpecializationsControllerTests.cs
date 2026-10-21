using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.API.Controllers;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;
using Xunit;

namespace Taxonomy.UnitTests.Controllers;

public class SpecializationsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<SpecializationsController>> _loggerMock;
    private readonly SpecializationsController _controller;

    public SpecializationsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<SpecializationsController>>();
        _controller = new SpecializationsController(_mediatorMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetList_ShouldReturnOkWithPagedResult()
    {
        // Arrange
        var pagedResult = PagedResult<SpecializationDto>.Create(
            new List<SpecializationDto>
            {
                new SpecializationDto { SpecializationId = 1, SpecializationCode = "SE_IS", SpecializationName = "Information Systems" }
            },
            1, 1, 20
        );

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetSpecializationsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetList("IS", 1, true, 1, 20, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<SpecializationDto>>>().Subject;
        apiResponse.Data.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetById_ShouldReturnOkWithDetail()
    {
        // Arrange
        var detailDto = new SpecializationDetailDto
        {
            SpecializationId = 1,
            SpecializationCode = "SE_IS",
            SpecializationName = "Information Systems"
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetSpecializationByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetById(1, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SpecializationDetailDto>>().Subject;
        apiResponse.Data.SpecializationCode.Should().Be("SE_IS");
    }

    [Fact]
    public async Task Create_ShouldReturnCreatedAtAction()
    {
        // Arrange
        var request = new CreateSpecializationRequest(1, "SE_IS", "Information Systems", "Desc", true);
        var createdDto = new SpecializationDto
        {
            SpecializationId = 10,
            MajorId = 1,
            SpecializationCode = "SE_IS",
            SpecializationName = "Information Systems"
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<CreateSpecializationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        // Act
        var result = await _controller.Create(request, CancellationToken.None);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(SpecializationsController.GetById));
    }

    [Fact]
    public async Task Update_ShouldReturnOk()
    {
        // Arrange
        var request = new UpdateSpecializationRequest("Updated Name", "Updated Desc", true);
        var updatedDto = new SpecializationDto
        {
            SpecializationId = 10,
            SpecializationName = "Updated Name"
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<UpdateSpecializationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedDto);

        // Act
        var result = await _controller.Update(10, request, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SpecializationDto>>().Subject;
        apiResponse.Data.SpecializationName.Should().Be("Updated Name");
    }

    [Fact]
    public async Task Delete_ShouldReturnOk()
    {
        // Arrange
        _mediatorMock.Setup(m => m.Send(It.IsAny<DeleteSpecializationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(10, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeOfType<ApiResponse>();
    }
    [Fact]
    public async Task GetList_WithDefaultParameters_ShouldReturnOk()
    {
        // Arrange
        var pagedResult = PagedResult<SpecializationDto>.Create(
            new List<SpecializationDto>(),
            0, 1, 20
        );

        _mediatorMock.Setup(m => m.Send(It.Is<GetSpecializationsListQuery>(q => q.SearchTerm == null && q.MajorId == null && q.IsActive == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        // Act
        var result = await _controller.GetList(null, null, null, 1, 20, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<SpecializationDto>>>().Subject;
        apiResponse.Data.TotalCount.Should().Be(0);
    }

    [Theory]
    [InlineData("sub", "88")]
    [InlineData("staff_id", "77")]
    [InlineData("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", "66")]
    public async Task Create_WithVariousClaims_ShouldExtractStaffId(string claimType, string claimValue)
    {
        // Arrange
        var user = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]
        {
            new System.Security.Claims.Claim(claimType, claimValue)
        }));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { User = user }
        };

        var request = new CreateSpecializationRequest(1, "SE_AI", "AI Systems", "Desc", true);
        var createdDto = new SpecializationDto { SpecializationId = 20, SpecializationCode = "SE_AI" };

        _mediatorMock.Setup(m => m.Send(It.Is<CreateSpecializationCommand>(c => c.AdminStaffId == long.Parse(claimValue)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        // Act
        var result = await _controller.Create(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
    }

    [Fact]
    public async Task Create_WithoutUserClaims_ShouldPassNullAdminStaffId()
    {
        // Arrange
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
        };

        var request = new CreateSpecializationRequest(1, "SE_ML", "ML Systems", "Desc", true);
        var createdDto = new SpecializationDto { SpecializationId = 21, SpecializationCode = "SE_ML" };

        _mediatorMock.Setup(m => m.Send(It.Is<CreateSpecializationCommand>(c => c.AdminStaffId == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        // Act
        var result = await _controller.Create(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
    }
}
