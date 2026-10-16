using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Governance.API.Controllers;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Queries.Moderation;
using Governance.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Governance.Tests.Controllers;

public class ModerationControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly ModerationController _controller;

    public ModerationControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _controller = new ModerationController(_mediatorMock.Object);

        var httpContext = new DefaultHttpContext();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    private void SetModeratorUser(long staffId, string role = "CommunityModerator")
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", staffId.ToString()),
            new Claim("role", role)
        }, "TestAuth");
        _controller.HttpContext.User = new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task LockDiscussion_ValidStaff_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Discussion 10 has been locked successfully.",
            TargetId: 10,
            TargetType: "DISCUSSION",
            ActionType: "LOCK_DISCUSSION",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<LockUnlockDiscussionCommand>(c => c.DiscussionId == 10 && c.IsLocked && c.PerformedByStaffId == 5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new ModerationActionRequest("Spam");
        var result = await _controller.LockDiscussion(10, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);

        var apiResponse = okResult.Value as ApiResponse<ModerationActionResponseDto>;
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.ActionType.Should().Be("LOCK_DISCUSSION");
    }

    [Fact]
    public async Task UnlockDiscussion_ValidStaff_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Discussion 10 has been unlocked successfully.",
            TargetId: 10,
            TargetType: "DISCUSSION",
            ActionType: "UNLOCK_DISCUSSION",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<LockUnlockDiscussionCommand>(c => c.DiscussionId == 10 && !c.IsLocked && c.PerformedByStaffId == 5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new ModerationActionRequest("Reopened");
        var result = await _controller.UnlockDiscussion(10, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);

        var apiResponse = okResult.Value as ApiResponse<ModerationActionResponseDto>;
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.ActionType.Should().Be("UNLOCK_DISCUSSION");
    }

    [Fact]
    public async Task HideContent_ValidStaff_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Content QUESTION #25 has been hidden successfully.",
            TargetId: 25,
            TargetType: "QUESTION",
            ActionType: "HIDE_CONTENT",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<HideUnhideContentCommand>(c => c.TargetType == "QUESTION" && c.TargetId == 25 && c.IsHidden), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new ModerationActionRequest("Offensive language");
        var result = await _controller.HideContent("QUESTION", 25, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task UnhideContent_ValidStaff_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Content ARTICLE #30 has been unhidden successfully.",
            TargetId: 30,
            TargetType: "ARTICLE",
            ActionType: "UNHIDE_CONTENT",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<HideUnhideContentCommand>(c => c.TargetType == "ARTICLE" && c.TargetId == 30 && !c.IsHidden), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new ModerationActionRequest("Reviewed and verified");
        var result = await _controller.UnhideContent("ARTICLE", 30, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task PinDiscussion_DiscussionsRoute_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Discussion 40 has been pinned successfully.",
            TargetId: 40,
            TargetType: "DISCUSSION",
            ActionType: "PIN_CONTENT",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<PinUnpinDiscussionCommand>(c => c.DiscussionId == 40 && c.IsPinned && c.CourseNodeId == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var result = await _controller.PinDiscussion(40, null, new ModerationActionRequest("Pinned"), CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task PinDiscussion_NodesRoute_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Discussion 40 has been pinned to course node 3 successfully.",
            TargetId: 40,
            TargetType: "DISCUSSION",
            ActionType: "PIN_CONTENT",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<PinUnpinDiscussionCommand>(c => c.DiscussionId == 40 && c.IsPinned && c.CourseNodeId == 3), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var result = await _controller.PinDiscussion(40, 3, new ModerationActionRequest("Pinned to node"), CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task UnpinDiscussion_NodesRoute_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Discussion 40 has been unpinned to course node 3 successfully.",
            TargetId: 40,
            TargetType: "DISCUSSION",
            ActionType: "UNPIN_CONTENT",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<PinUnpinDiscussionCommand>(c => c.DiscussionId == 40 && !c.IsPinned && c.CourseNodeId == 3), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var result = await _controller.UnpinDiscussion(40, 3, new ModerationActionRequest("Unpinned"), CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task IssueWarning_UsersRoute_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Warning successfully issued to user ID 99.",
            TargetId: 99,
            TargetType: "USER",
            ActionType: "WARN",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<IssueWarningToUserCommand>(c => c.TargetUserId == 99 && c.Reason == "Inappropriate behavior"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new IssueWarningRequest(Reason: "Inappropriate behavior");
        var result = await _controller.IssueWarning(99, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task IssueWarning_WithPayloadResolvedReason_ReturnsOk()
    {
        SetModeratorUser(5);

        var responseDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Warning successfully issued to user ID 88.",
            TargetId: 88,
            TargetType: "USER",
            ActionType: "WARN",
            Timestamp: DateTime.UtcNow
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<IssueWarningToUserCommand>(c => c.TargetUserId == 88 && c.Reason == "[ACADEMIC_MISCONDUCT] Shared exam answers"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseDto);

        var request = new IssueWarningRequest(
            TargetUserId: 88,
            WarningType: "ACADEMIC_MISCONDUCT",
            WarningMessage: "Shared exam answers"
        );
        var result = await _controller.IssueWarning(null, request, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task GetContentList_ReturnsOk()
    {
        SetModeratorUser(5);

        var paged = new PagedResult<CommunityContentItemDto>
        {
            Items = new List<CommunityContentItemDto>(),
            TotalCount = 0,
            PageNumber = 1,
            PageSize = 20
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetCommunityContentListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);

        var result = await _controller.GetContentList("QUESTION", "OPEN", null, null, 1, 20, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task GetContentDetail_ReturnsOk()
    {
        SetModeratorUser(5);

        var detail = new CommunityContentDetailDto(
            Id: 10,
            ContentType: "QUESTION",
            Title: "Test",
            Body: "Body",
            AuthorUserId: 1,
            AuthorName: "User",
            CourseNodeId: null,
            IsPinned: false,
            AreCommentsLocked: false,
            Status: "OPEN",
            ViewCount: 10,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow,
            RelatedReports: new List<CommunityReportSummaryDto>(),
            ActionHistory: new List<CommunityActionSummaryDto>()
        );

        _mediatorMock
            .Setup(m => m.Send(It.Is<GetCommunityContentDetailQuery>(q => q.TargetType == "QUESTION" && q.TargetId == 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        var result = await _controller.GetContentDetail("QUESTION", 10, CancellationToken.None);

        var okResult = result as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Action_WithoutSubjectClaim_ThrowsGovernanceException()
    {
        // No claims set on user
        _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

        await Assert.ThrowsAsync<GovernanceException>(() =>
            _controller.LockDiscussion(10, new ModerationActionRequest(), CancellationToken.None));
    }
}
