using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Governance.API;
using Governance.API.Controllers;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Features.Commands.Reports;
using Governance.Application.Features.Queries.GovernanceAccounts;
using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Governance.Tests.Controllers;

public sealed class GovernanceControllersCoverageTests
{
    // ─── GovernanceAccountsController ────────────────────────────────────────

    private static GovernanceAccountsController BuildAccountsController(
        IMediator mediator,
        ClaimsPrincipal? user = null,
        string? actorHeader = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = user ?? new ClaimsPrincipal(new ClaimsIdentity());
        if (actorHeader is not null)
        {
            httpContext.Request.Headers["X-Governance-Account-Id"] = actorHeader;
        }

        return new GovernanceAccountsController(mediator, Mock.Of<ILogger<GovernanceAccountsController>>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task GovernanceAccountsController_GetListAndGetById_ReturnOk()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetGovernanceAccountsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagedResult<GovernanceAccountDto>.Create(new List<GovernanceAccountDto>(), 2, 1, 20));
        mediator.Setup(m => m.Send(It.IsAny<GetGovernanceAccountByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GovernanceAccountDetailDto { GovernanceAccountId = 5, UserId = 50, GovernanceRole = "ADMIN", IsActive = true });

        var ctrl = BuildAccountsController(mediator.Object);

        (await ctrl.GetList("ADMIN", true, 1, 20, CancellationToken.None)).Should().BeOfType<OkObjectResult>();
        (await ctrl.GetById(5, CancellationToken.None)).Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GovernanceAccountsController_ApplyAction_UsesSubClaim()
    {
        var mediator = new Mock<IMediator>();
        CreateGovernanceActionCommand? captured = null;
        mediator.Setup(m => m.Send(It.IsAny<CreateGovernanceActionCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<GovernanceActionDto>, CancellationToken>((req, _) => captured = (CreateGovernanceActionCommand)req)
            .ReturnsAsync(new GovernanceActionDto { GovernanceActionId = 1, ActionType = "WARN", Reason = "Policy" });

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "77") }, "test"));
        var ctrl = BuildAccountsController(mediator.Object, user);

        var res = await ctrl.ApplyAction(10, new CreateGovernanceActionRequest { ActionType = "WARN", Reason = "Policy" });
        res.Should().BeOfType<CreatedAtActionResult>();
        captured!.PerformedByAccountId.Should().Be(77);
    }

    [Fact]
    public async Task GovernanceAccountsController_UpdateRole_UsesNameIdentifierAndHeaderAndFallback()
    {
        var mediator = new Mock<IMediator>();
        var capturedPerformers = new List<long>();
        mediator.Setup(m => m.Send(It.IsAny<UpdateGovernanceAccountRoleCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<GovernanceAccountDto>, CancellationToken>((req, _) =>
                capturedPerformers.Add(((UpdateGovernanceAccountRoleCommand)req).PerformedByAccountId))
            .ReturnsAsync(new GovernanceAccountDto { GovernanceAccountId = 10, UserId = 100, GovernanceRole = "ADMIN", IsActive = true });

        // 1. ClaimTypes.NameIdentifier
        var userNi = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "88") }, "test"));
        await BuildAccountsController(mediator.Object, userNi).UpdateRole(10, new UpdateGovernanceRoleRequest("ADMIN"));

        // 2. X-Governance-Account-Id header
        await BuildAccountsController(mediator.Object, actorHeader: "99").UpdateRole(10, new UpdateGovernanceRoleRequest("ADMIN"));

        // 3. Fallback default 1L
        await BuildAccountsController(mediator.Object, actorHeader: "invalid").UpdateRole(10, new UpdateGovernanceRoleRequest("ADMIN"));

        capturedPerformers.Should().Equal(88L, 99L, 1L);
    }

    [Fact]
    public async Task GovernanceAccountsController_WipeAccount_ReturnsOk()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<WipeUserAccountCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var ctrl = BuildAccountsController(mediator.Object);
        var res = await ctrl.WipeAccount(15, new WipeUserAccountRequest { Reason = "GDPR" });
        res.Should().BeOfType<OkObjectResult>();
    }

    // ─── ReportsController ───────────────────────────────────────────────────

    private static ReportsController BuildReportsController(
        IMediator mediator,
        string? sub = "42",
        string? forwardedFor = null,
        IPAddress? remoteIp = null)
    {
        var httpContext = new DefaultHttpContext();
        if (sub is not null)
        {
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", sub) }, "test"));
        }
        if (forwardedFor is not null)
        {
            httpContext.Request.Headers["X-Forwarded-For"] = forwardedFor;
        }
        httpContext.Request.Headers.UserAgent = "UnitTestAgent/1.0";
        httpContext.Connection.RemoteIpAddress = remoteIp;

        return new ReportsController(mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task ReportsController_CreateListGetProcess_ReturnExpectedStatusCodes()
    {
        var sampleDto = new ContentReportDto(1, 42, null, "QUESTION", 9, "SPAM", "desc", null, "PENDING", null, DateTime.UtcNow, null);
        var sampleDetail = new ContentReportDetailDto(1, 42, null, "QUESTION", 9, "SPAM", "desc", null, "PENDING", null, DateTime.UtcNow, null, null, Array.Empty<ReportGovernanceActionDto>());

        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<CreateContentReportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleDto);
        mediator.Setup(m => m.Send(It.IsAny<GetReportsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagedResult<ContentReportDto>.Create(new List<ContentReportDto> { sampleDto }, 1, 1, 20));
        mediator.Setup(m => m.Send(It.IsAny<GetReportQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleDetail);
        mediator.Setup(m => m.Send(It.IsAny<ProcessContentReportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleDto);

        var ctrl = BuildReportsController(mediator.Object, sub: "42", forwardedFor: "10.0.0.1");

        var createRes = await ctrl.Create(new CreateContentReportRequest("QUESTION", 9, "SPAM", "desc"), CancellationToken.None);
        createRes.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(201);

        (await ctrl.List(CancellationToken.None)).Should().BeOfType<OkObjectResult>();
        (await ctrl.Get(1, CancellationToken.None)).Should().BeOfType<OkObjectResult>();
        (await ctrl.Process(1, new ProcessReportRequest("RESOLVED", "Done"), CancellationToken.None)).Should().BeOfType<OkObjectResult>();

        // Also cover fallback RemoteIpAddress branch when X-Forwarded-For is absent
        var ctrlNoFwd = BuildReportsController(mediator.Object, sub: "42", remoteIp: IPAddress.Loopback);
        (await ctrlNoFwd.Process(1, new ProcessReportRequest("REJECTED", "No violation"), CancellationToken.None)).Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task ReportsController_MissingOrInvalidSub_ThrowsGovernanceException()
    {
        var mediator = new Mock<IMediator>();
        var ctrl = BuildReportsController(mediator.Object, sub: "0");
        await Assert.ThrowsAsync<GovernanceException>(() =>
            ctrl.Create(new CreateContentReportRequest("QUESTION", 1, "SPAM"), CancellationToken.None));
    }

    // ─── EnvLoader ───────────────────────────────────────────────────────────

    [Fact]
    public void EnvLoader_Load_ParsesCommentsQuotesAndSkipsExistingVars()
    {
        var originalDir = Directory.GetCurrentDirectory();
        var tempDir = Path.Combine(Path.GetTempPath(), "fhub_env_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var kPlain = "FHUB_TEST_PLAIN_" + Guid.NewGuid().ToString("N");
        var kDouble = "FHUB_TEST_DBL_" + Guid.NewGuid().ToString("N");
        var kSingle = "FHUB_TEST_SGL_" + Guid.NewGuid().ToString("N");
        var kExisting = "FHUB_TEST_EXIST_" + Guid.NewGuid().ToString("N");

        try
        {
            Environment.SetEnvironmentVariable(kExisting, "KEEP_ME");
            File.WriteAllText(Path.Combine(tempDir, ".env"), string.Join(Environment.NewLine, new[]
            {
                "",
                "# comment line",
                "NO_EQUALS_LINE",
                "=missing_key",
                $"{kPlain}=plain_val",
                $"{kDouble}=\"double_val\"",
                $"{kSingle}='single_val'",
                $"{kExisting}=overwrite_attempt",
            }));

            Directory.SetCurrentDirectory(tempDir);
            EnvLoader.Load();

            Environment.GetEnvironmentVariable(kPlain).Should().Be("plain_val");
            Environment.GetEnvironmentVariable(kDouble).Should().Be("double_val");
            Environment.GetEnvironmentVariable(kSingle).Should().Be("single_val");
            Environment.GetEnvironmentVariable(kExisting).Should().Be("KEEP_ME");
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDir);
            Environment.SetEnvironmentVariable(kPlain, null);
            Environment.SetEnvironmentVariable(kDouble, null);
            Environment.SetEnvironmentVariable(kSingle, null);
            Environment.SetEnvironmentVariable(kExisting, null);
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
