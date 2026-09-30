using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Moq;

namespace Governance.Tests.Handlers.GovernanceAccounts;

public sealed class WipeUserAccountHandlerTests
{
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();
    private readonly Mock<IGovernanceActionRepository> _actionRepoMock = new();

    private WipeUserAccountHandler CreateHandler()
        => new(_accountRepoMock.Object, _actionRepoMock.Object);

    private static GovernanceAccount MakeAccount(long id, bool isActive = true)
        => new() { GovernanceAccountId = id, UserId = id * 10, GovernanceRole = "USER", IsActive = isActive };

    [Fact]
    public async Task Handle_DeactivatesAccount_AndRecordsWipeAction()
    {
        var target = MakeAccount(2);
        var performer = MakeAccount(1);

        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(performer);
        _accountRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _actionRepoMock.Setup(r => r.AddAsync(It.IsAny<GovernanceAction>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _actionRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await CreateHandler().Handle(
            new WipeUserAccountCommand(2, 1, "GDPR erasure request"),
            CancellationToken.None);

        Assert.False(target.IsActive);
        _actionRepoMock.Verify(r => r.AddAsync(
            It.Is<GovernanceAction>(a => a.ActionType == "WIPE_DATA"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenTargetMissing()
    {
        _accountRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((GovernanceAccount?)null);

        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(
            () => CreateHandler().Handle(
                new WipeUserAccountCommand(99, 1, "Reason"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenSelfWipe()
    {
        var admin = MakeAccount(1);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(admin);

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(
                new WipeUserAccountCommand(1, 1, "Self wipe"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenPerformerMissing()
    {
        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(MakeAccount(2));
        _accountRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((GovernanceAccount?)null);

        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(
            () => CreateHandler().Handle(
                new WipeUserAccountCommand(2, 99, "Reason"),
                CancellationToken.None));
    }
}

// Helper extension for MakeAccount with role
file static class AccountExtensions
{
    public static GovernanceAccount MakeAccount(long id, string role = "USER", bool isActive = true)
        => new() { GovernanceAccountId = id, UserId = id * 10, GovernanceRole = role, IsActive = isActive };
}
