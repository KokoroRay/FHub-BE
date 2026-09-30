using AutoMapper;
using Governance.Application.Features.Commands.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;

namespace Governance.Tests.Handlers.Verifications;

public sealed class ProcessVerificationRequestHandlerTests
{
    private readonly Mock<IVerificationRequestRepository> _requestRepoMock = new();
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private ProcessVerificationRequestHandler CreateHandler()
        => new(_requestRepoMock.Object, _accountRepoMock.Object, _mapper);

    private static ManualVerificationRequest MakePendingRequest(long id)
        => new()
        {
            ManualVerificationRequestId = id,
            RequesterAccountId = 10,
            VerificationType = "STUDENT_ID",
            StudentCode = "SE123456",
            Status = "PENDING",
            SubmittedAt = DateTime.UtcNow
        };

    [Fact]
    public async Task Handle_ApprovesRequest_WhenPending()
    {
        var request = MakePendingRequest(1);
        var reviewer = new GovernanceAccount { GovernanceAccountId = 5, UserId = 50, IsActive = true };

        _requestRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _accountRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(reviewer);
        _requestRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var command = new ProcessVerificationRequestCommand(1, 5, "APPROVED", "Looks good");
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        Assert.Equal("APPROVED", result.Status);
        Assert.Equal(5, result.ReviewerAccountId);
        Assert.Equal("Looks good", result.ReviewNote);
        Assert.NotNull(result.ReviewedAt);
    }

    [Fact]
    public async Task Handle_RejectsRequest_WhenPending()
    {
        var request = MakePendingRequest(2);
        var reviewer = new GovernanceAccount { GovernanceAccountId = 5, UserId = 50, IsActive = true };

        _requestRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _accountRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(reviewer);
        _requestRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var command = new ProcessVerificationRequestCommand(2, 5, "REJECTED", "Invalid document");
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        Assert.Equal("REJECTED", result.Status);
        Assert.Equal("Invalid document", result.ReviewNote);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenRequestMissing()
    {
        _requestRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ManualVerificationRequest?)null);

        await Assert.ThrowsAsync<VerificationRequestNotFoundException>(
            () => CreateHandler().Handle(
                new ProcessVerificationRequestCommand(99, 5, "APPROVED", null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenAlreadyProcessed()
    {
        var request = MakePendingRequest(3);
        request.Status = "APPROVED"; // Already processed

        _requestRepoMock.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(
                new ProcessVerificationRequestCommand(3, 5, "APPROVED", null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsArgumentException_WhenInvalidStatus()
    {
        var request = MakePendingRequest(4);
        var reviewer = new GovernanceAccount { GovernanceAccountId = 5, UserId = 50, IsActive = true };

        _requestRepoMock.Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _accountRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(reviewer);

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateHandler().Handle(
                new ProcessVerificationRequestCommand(4, 5, "INVALID_STATUS", null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenReviewerMissing()
    {
        var request = MakePendingRequest(5);
        _requestRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _accountRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GovernanceAccount?)null);

        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(
            () => CreateHandler().Handle(
                new ProcessVerificationRequestCommand(5, 99, "APPROVED", null),
                CancellationToken.None));
    }
}
