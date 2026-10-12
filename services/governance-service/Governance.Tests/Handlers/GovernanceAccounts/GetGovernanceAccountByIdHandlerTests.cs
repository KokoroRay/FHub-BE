using AutoMapper;
using Governance.Application.Features.Queries.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;

namespace Governance.Tests.Handlers.GovernanceAccounts;

public sealed class GetGovernanceAccountByIdHandlerTests
{
    private readonly Mock<IGovernanceAccountRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetGovernanceAccountByIdHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsDetail_WhenAccountExists()
    {
        var account = new GovernanceAccount
        {
            GovernanceAccountId = 5,
            UserId = 100,
            GovernanceRole = "USER",
            IsActive = true,
            PerformedGovernanceActions = new List<GovernanceAction>(),
            ReviewedVerificationRequests = new List<ManualVerificationRequest>()
        };

        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = await CreateHandler().Handle(
            new GetGovernanceAccountByIdQuery(5),
            CancellationToken.None);

        Assert.Equal(5, result.GovernanceAccountId);
        Assert.Equal(100, result.UserId);
        Assert.Equal("USER", result.GovernanceRole);
        Assert.True(result.IsActive);
        Assert.Empty(result.ActionHistory);
        Assert.Empty(result.VerificationRequests);
    }

    [Fact]
    public async Task Handle_ThrowsNotFoundException_WhenAccountMissing()
    {
        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GovernanceAccount?)null);

        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(
            () => CreateHandler().Handle(
                new GetGovernanceAccountByIdQuery(99),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ReturnsActionHistory_WhenActionsExist()
    {
        var action = new GovernanceAction
        {
            GovernanceActionId = 10,
            ActionType = "SUSPEND",
            Reason = "Policy violation",
            PerformedByAccountId = 1,
            StartsAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        var account = new GovernanceAccount
        {
            GovernanceAccountId = 5,
            UserId = 100,
            GovernanceRole = "USER",
            IsActive = false,
            PerformedGovernanceActions = new List<GovernanceAction> { action },
            ReviewedVerificationRequests = new List<ManualVerificationRequest>()
        };

        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = await CreateHandler().Handle(
            new GetGovernanceAccountByIdQuery(5),
            CancellationToken.None);

        Assert.Single(result.ActionHistory);
        Assert.Equal("SUSPEND", result.ActionHistory[0].ActionType);
    }
}
