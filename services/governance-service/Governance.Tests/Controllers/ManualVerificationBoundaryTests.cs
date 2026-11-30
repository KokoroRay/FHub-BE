using System.Security.Claims;
using Governance.API.Controllers;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Commands.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Governance.Tests.Controllers;

public sealed class ManualVerificationBoundaryTests
{
    private readonly Mock<IMediator> mediator = new();
    private readonly Mock<IVerificationRequestRepository> requests = new();
    private readonly Mock<IGovernanceAccountRepository> accounts = new();
    private ManualVerificationsController Controller(string? claim = null, string claimType = "sub", string? header = null)
    {
        var controller = new ManualVerificationsController(mediator.Object, requests.Object, accounts.Object, MapperHelper.Create(), NullLogger<ManualVerificationsController>.Instance);
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claim == null ? Array.Empty<Claim>() : new[] { new Claim(claimType, claim) }, "test"));
        if (header != null) context.Request.Headers["X-Governance-Account-Id"] = header;
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bad")]
    [InlineData("0")]
    [InlineData("-1")]
    public async Task Invalid_subject_cannot_submit_or_process(string? claim)
    {
        var controller = Controller(claim);
        Assert.IsType<BadRequestObjectResult>(await controller.Submit(new("STUDENT_ID", "SE123456", null, null)));
        Assert.IsType<BadRequestObjectResult>(await controller.Process(1, new() { Status = "APPROVED" }));
        mediator.Verify(x => x.Send(It.IsAny<IRequest<ManualVerificationRequestDto>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("sub")]
    [InlineData(ClaimTypes.NameIdentifier)]
    public async Task Submit_uses_authenticated_identity_and_returns_created(string claimType)
    {
        mediator.Setup(x => x.Send(It.Is<SubmitVerificationRequestCommand>(c => c.RequesterUserId == 10 && c.StudentCode == "SE123456"), It.IsAny<CancellationToken>())).ReturnsAsync(new ManualVerificationRequestDto { ManualVerificationRequestId = 9 });
        var result = Assert.IsType<CreatedAtActionResult>(await Controller("10", claimType).Submit(new("STUDENT_ID", "SE123456", null, null)));
        Assert.Equal(201, result.StatusCode);
        Assert.Equal(9, Assert.IsType<ApiResponse<ManualVerificationRequestDto>>(result.Value).Data!.ManualVerificationRequestId);
    }

    [Theory]
    [InlineData("staff")]
    [InlineData("account")]
    [InlineData("create")]
    [InlineData("header")]
    public async Task Processing_resolves_or_provisions_reviewer_and_forwards_governance_id(string source)
    {
        var reviewer = new GovernanceAccount { GovernanceAccountId = 99, StaffId = 10 };
        if (source == "staff") accounts.Setup(x => x.GetByStaffIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(reviewer);
        if (source == "account") accounts.Setup(x => x.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(reviewer);
        accounts.Setup(x => x.AddAsync(It.IsAny<GovernanceAccount>(), It.IsAny<CancellationToken>())).Callback<GovernanceAccount, CancellationToken>((a, _) => a.GovernanceAccountId = 99).Returns(Task.CompletedTask);
        mediator.Setup(x => x.Send(It.Is<ProcessVerificationRequestCommand>(c => c.ReviewerAccountId == 99 && c.ManualVerificationRequestId == 5), It.IsAny<CancellationToken>())).ReturnsAsync(new ManualVerificationRequestDto { Status = "APPROVED" });
        var result = await Controller(source == "header" ? null : "10", header: source == "header" ? "10" : null).Process(5, new() { Status = "APPROVED" });
        Assert.IsType<OkObjectResult>(result);
        accounts.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), source is "create" or "header" ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Read_endpoints_map_results_and_handle_missing_requests()
    {
        var request = new ManualVerificationRequest { ManualVerificationRequestId = 9, RequesterUserId = 10, VerificationType = "STUDENT_ID", Status = "PENDING" };
        requests.Setup(x => x.GetListAsync("PENDING", 1, 50, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { request });
        requests.Setup(x => x.GetByIdAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        requests.Setup(x => x.GetPendingByAccountIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        // Student self-access allowed for own userId, forbidden for another userId
        var studentController = Controller("10");
        var byUser = Assert.IsType<OkObjectResult>(await studentController.GetByUserId(10));
        Assert.Equal(9, Assert.IsType<ApiResponse<ManualVerificationRequestDto>>(byUser.Value).Data!.ManualVerificationRequestId);
        Assert.IsType<ForbidResult>(await studentController.GetByUserId(999));

        // Admin/Moderator can read any userId
        var adminController = Controller("1");
        adminController.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim("sub", "1"), new Claim(ClaimTypes.Role, "Admin") }, "test"));
        Assert.IsType<OkObjectResult>(await adminController.GetList("PENDING"));
        Assert.IsType<OkObjectResult>(await adminController.GetById(9));
        Assert.IsType<NotFoundObjectResult>(await adminController.GetById(999));
        requests.Setup(x => x.GetLatestByUserIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        Assert.IsType<OkObjectResult>(await adminController.GetByUserId(10));
        var missing = Assert.IsType<OkObjectResult>(await adminController.GetByUserId(999));
        Assert.Null(Assert.IsType<ApiResponse<ManualVerificationRequestDto>>(missing.Value).Data);
    }
}
