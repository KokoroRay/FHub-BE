using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Taxonomy.API.Controllers;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusList;
using Xunit;

namespace Taxonomy.Tests.Controllers;

public class CampusesControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly CampusesController _controller;

    public CampusesControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _controller = new CampusesController(_mediatorMock.Object);
    }

    [Fact]
    public async Task Create_ValidRequest_ShouldReturnCreatedAtAction()
    {
        // Arrange
        var command = new CreateCampusCommand
        {
            CampusCode = "HN01",
            CampusName = "Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        var expectedDto = new CampusDto
        {
            CampusId = 1,
            CampusCode = "HN01",
            CampusName = "Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<CreateCampusCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var result = await _controller.Create(command, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(CampusesController.GetById));
        createdResult.RouteValues!["id"].Should().Be(1L);

        createdResult.Value.Should().BeEquivalentTo(expectedDto);
    }

    [Fact]
    public async Task GetList_ValidQuery_ShouldReturnOkWithPagedResult()
    {
        // Arrange
        var pagedResult = PagedResult<CampusDto>.Create(
            new List<CampusDto>
            {
                new() { CampusId = 1, CampusCode = "HN01", CampusName = "Hanoi Campus", City = "Hanoi", IsActive = true }
            },
            1,
            1,
            20);

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCampusListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        var query = new GetCampusListQuery { PageNumber = 1, PageSize = 20 };

        // Act
        var result = await _controller.GetList(query, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var data = okResult.Value.Should().BeOfType<PagedResult<CampusDto>>().Subject;
        data.Items.Should().HaveCount(1);
        data.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetById_ExistingId_ShouldReturnOkWithCampusDetail()
    {
        // Arrange
        var detailDto = new CampusDto
        {
            CampusId = 1,
            CampusCode = "HN01",
            CampusName = "Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCampusByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetById(1, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var data = okResult.Value.Should().BeOfType<CampusDto>().Subject;
        data.CampusCode.Should().Be("HN01");
    }

    [Fact]
    public async Task Update_ValidRequest_ShouldReturnOkWithUpdatedCampus()
    {
        // Arrange
        var command = new UpdateCampusCommand
        {
            CampusId = 1,
            CampusCode = "HN01",
            CampusName = "Updated Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        var expectedDto = new CampusDto
        {
            CampusId = 1,
            CampusCode = "HN01",
            CampusName = "Updated Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<UpdateCampusCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var result = await _controller.Update(1, command, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var data = okResult.Value.Should().BeOfType<CampusDto>().Subject;
        data.CampusName.Should().Be("Updated Hanoi Campus");
    }

    [Fact]
    public async Task Update_MismatchedId_ShouldReturnBadRequest()
    {
        // Arrange
        var command = new UpdateCampusCommand
        {
            CampusId = 2, // Mismatched ID
            CampusCode = "HN01",
            CampusName = "Updated Hanoi Campus",
            City = "Hanoi",
            IsActive = true
        };

        // Act
        var result = await _controller.Update(1, command, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task Delete_ValidId_ShouldReturnNoContent()
    {
        // Arrange
        _mediatorMock.Setup(m => m.Send(It.IsAny<DeleteCampusCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1, CancellationToken.None);

        // Assert
        var noContentResult = result.Should().BeOfType<NoContentResult>().Subject;
        noContentResult.StatusCode.Should().Be(204);
    }

    [Fact]
    public void GetList_Endpoint_ShouldHaveAuthorizeAttribute_WithCommunityModeratorAndAdminRoles()
    {
        var method = typeof(CampusesController).GetMethod(nameof(CampusesController.GetList));
        var authAttribute = method?.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .FirstOrDefault() as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;

        authAttribute.Should().NotBeNull();
        authAttribute!.Roles.Should().Contain("CommunityModerator");
        authAttribute.Roles.Should().Contain("Admin");
    }

    [Fact]
    public void GetById_Endpoint_ShouldHaveAuthorizeAttribute_WithCommunityModeratorAndAdminRoles()
    {
        var method = typeof(CampusesController).GetMethod(nameof(CampusesController.GetById));
        var authAttribute = method?.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .FirstOrDefault() as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;

        authAttribute.Should().NotBeNull();
        authAttribute!.Roles.Should().Contain("CommunityModerator");
        authAttribute.Roles.Should().Contain("Admin");
    }
}

