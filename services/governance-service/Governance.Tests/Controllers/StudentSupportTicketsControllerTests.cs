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

public class StudentSupportTicketsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<StudentSupportTicketsController>> _loggerMock;
    private readonly StudentSupportTicketsController _controller;

    public StudentSupportTicketsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<StudentSupportTicketsController>>();
        _controller = new StudentSupportTicketsController(_mediatorMock.Object, _loggerMock.Object);

        var httpContext = new DefaultHttpContext();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    private void SetStudentUser(long userId)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("role", "Student")
        }, "TestAuth");
        _controller.HttpContext.User = new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task Create_WithValidStudentToken_ReturnsCreatedAtAction()
    {
        SetStudentUser(101);

        var ticketDto = new SupportTicketDto
        {
            SupportTicketId = 5,
            SubmitterUserId = 101,
            TicketNumber = "TK-20261014-ABCDE",
            Subject = "Cần hỗ trợ đăng ký môn",
            Category = "ACADEMIC",
            Status = "OPEN"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<CreateSupportTicketCommand>(c => c.SubmitterUserId == 101 && c.Subject == "Cần hỗ trợ đăng ký môn"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticketDto);

        var request = new CreateSupportTicketRequest
        {
            Subject = "Cần hỗ trợ đăng ký môn",
            Category = "ACADEMIC",
            Description = "Em bị lỗi trùng lịch thi khi đăng ký môn học."
        };

        var result = await _controller.Create(request);

        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(StudentSupportTicketsController.GetById));

        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<SupportTicketDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.SupportTicketId.Should().Be(5);
    }

    [Fact]
    public async Task Create_WithoutIdentity_ReturnsBadRequest()
    {
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        var request = new CreateSupportTicketRequest
        {
            Subject = "Cần hỗ trợ",
            Category = "OTHER",
            Description = "Mô tả vấn đề"
        };

        var result = await _controller.Create(request);

        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task GetList_ReturnsOk_WithOwnTickets()
    {
        SetStudentUser(101);

        var pagedResult = new PagedResult<SupportTicketDto>
        {
            Items = new List<SupportTicketDto>
            {
                new() { SupportTicketId = 1, SubmitterUserId = 101, Subject = "Ticket 1", Status = "OPEN" }
            },
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetOwnSupportTicketsListQuery>(q => q.SubmitterUserId == 101), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        var result = await _controller.GetList("OPEN", null, null, null, 1, 20);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<PagedResult<SupportTicketDto>>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenTicketExists()
    {
        SetStudentUser(101);

        var detailDto = new SupportTicketDetailDto
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Subject = "My Ticket",
            Status = "OPEN",
            Messages = new List<SupportTicketMessageDto>()
        };

        _mediatorMock.Setup(m => m.Send(It.Is<GetOwnSupportTicketDetailQuery>(q => q.SupportTicketId == 1 && q.SubmitterUserId == 101), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        var result = await _controller.GetById(1);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SupportTicketDetailDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.SupportTicketId.Should().Be(1);
    }

    [Fact]
    public async Task AddReply_ReturnsCreatedAtAction()
    {
        SetStudentUser(101);

        var messageDto = new SupportTicketMessageDto
        {
            SupportTicketMessageId = 12,
            SupportTicketId = 1,
            SenderId = 101,
            SenderType = "USER",
            Body = "Em cảm ơn ạ."
        };

        _mediatorMock.Setup(m => m.Send(It.Is<AddOwnSupportTicketReplyCommand>(c => c.SupportTicketId == 1 && c.SubmitterUserId == 101), It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageDto);

        var request = new AddOwnSupportTicketReplyRequest
        {
            Body = "Em cảm ơn ạ."
        };

        var result = await _controller.AddReply(1, request);

        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(StudentSupportTicketsController.GetById));

        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<SupportTicketMessageDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Body.Should().Be("Em cảm ơn ạ.");
    }

    [Fact]
    public async Task UpdateStatus_ReturnsOk_WhenValid()
    {
        SetStudentUser(101);

        var ticketDto = new SupportTicketDto
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };

        _mediatorMock.Setup(m => m.Send(It.Is<UpdateOwnSupportTicketStatusCommand>(c => c.SupportTicketId == 1 && c.SubmitterUserId == 101 && c.Status == "CLOSED"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticketDto);

        var request = new UpdateOwnSupportTicketStatusRequest
        {
            Status = "CLOSED"
        };

        var result = await _controller.UpdateStatus(1, request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<SupportTicketDto>>().Subject;
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Status.Should().Be("CLOSED");
    }
}

