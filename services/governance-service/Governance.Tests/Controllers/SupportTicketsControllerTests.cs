using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Governance.API.Controllers;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Features.Queries.SupportTickets;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Governance.Tests.Controllers;

public class SupportTicketsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<SupportTicketsController>> _loggerMock;
    private readonly SupportTicketsController _controller;

    public SupportTicketsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<SupportTicketsController>>();
        _controller = new SupportTicketsController(_mediatorMock.Object, _loggerMock.Object);

        // Setup default HttpContext
        var httpContext = new DefaultHttpContext();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    [Fact]
    public async Task GetList_ReturnsOk_WithPagedResult()
    {
        // Arrange
        var pagedItems = new List<SupportTicketDto>
        {
            new() { SupportTicketId = 1, TicketNumber = "TKT-001", Status = "OPEN", Subject = "Issue 1" }
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetSupportTicketsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((pagedItems, 1));

        // Act
        var result = await _controller.GetList("OPEN", "HIGH", "ACADEMIC", "PRN211", null, null, 1, 20);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<SupportTicketDto>>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Items.Should().HaveCount(1);
        apiResponse.Data.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenTicketExists()
    {
        // Arrange
        var detailDto = new SupportTicketDetailDto
        {
            SupportTicketId = 1,
            TicketNumber = "TKT-001",
            Subject = "Test Ticket",
            Status = "OPEN",
            Category = "ACADEMIC"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetSupportTicketDetailQuery>(q => q.SupportTicketId == 1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SupportTicketDetailDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.SupportTicketId.Should().Be(1);
    }

    [Fact]
    public async Task AddReply_WithJwtSubClaim_ReturnsCreatedAtAction()
    {
        // Arrange: User authenticated via JWT with sub=4 (Community Moderator)
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "4"),
            new Claim("role", "CommunityModerator")
        }, "TestAuth"));
        _controller.HttpContext.User = user;

        var messageDto = new SupportTicketMessageDto
        {
            SupportTicketMessageId = 10,
            SupportTicketId = 1,
            SenderAccountId = 4,
            Body = "Resolution notes"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<AddSupportTicketReplyCommand>(c => c.SenderAccountId == 4 && c.SupportTicketId == 1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageDto);

        var request = new AddSupportTicketReplyRequest
        {
            Body = "Resolution notes",
            IsInternalNote = false
        };

        // Act
        var result = await _controller.AddReply(1, request);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(SupportTicketsController.GetById));

        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<SupportTicketMessageDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.SupportTicketMessageId.Should().Be(10);
    }

    [Fact]
    public async Task AddReply_WithHeaderFallback_ReturnsCreatedAtAction()
    {
        // Arrange: Header fallback X-Governance-Account-Id = 3
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        _controller.HttpContext.Request.Headers["X-Governance-Account-Id"] = "3";

        var messageDto = new SupportTicketMessageDto
        {
            SupportTicketMessageId = 11,
            SupportTicketId = 2,
            SenderAccountId = 3,
            Body = "Internal investigation note"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<AddSupportTicketReplyCommand>(c => c.SenderAccountId == 3), It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageDto);

        var request = new AddSupportTicketReplyRequest
        {
            Body = "Internal investigation note",
            IsInternalNote = true
        };

        // Act
        var result = await _controller.AddReply(2, request);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task AddReply_WithoutIdentity_ReturnsBadRequest()
    {
        // Arrange: No JWT sub and no header
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        var request = new AddSupportTicketReplyRequest
        {
            Body = "Reply body"
        };

        // Act
        var result = await _controller.AddReply(1, request);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task UpdateStatus_WithJwtSubClaim_ReturnsOk()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "4"),
            new Claim("role", "CommunityModerator")
        }, "TestAuth"));
        _controller.HttpContext.User = user;

        var ticketDto = new SupportTicketDto
        {
            SupportTicketId = 1,
            Status = "IN_PROGRESS",
            HandlerAccountId = 4
        };

        _mediatorMock.Setup(m => m.Send(It.Is<UpdateSupportTicketStatusCommand>(c => c.SupportTicketId == 1 && c.Status == "IN_PROGRESS" && c.HandlerAccountId == 4), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticketDto);

        var request = new UpdateSupportTicketStatusRequest
        {
            Status = "IN_PROGRESS"
        };

        // Act
        var result = await _controller.UpdateStatus(1, request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SupportTicketDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Status.Should().Be("IN_PROGRESS");
    }

    [Fact]
    public async Task UpdateStatus_WithoutIdentity_ReturnsBadRequest()
    {
        // Arrange: No identity
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        var request = new UpdateSupportTicketStatusRequest
        {
            Status = "RESOLVED"
        };

        // Act
        var result = await _controller.UpdateStatus(1, request);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public void Controller_ShouldHaveAuthorizeAttribute_WithCommunityModeratorRole()
    {
        var authAttribute = typeof(SupportTicketsController)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)[0]
            as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;

        authAttribute.Should().NotBeNull();
        authAttribute!.Roles.Should().Contain("CommunityModerator");
        authAttribute.Roles.Should().Contain("Admin");
    }
}
