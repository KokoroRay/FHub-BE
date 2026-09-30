using AutoMapper;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;

namespace Governance.Tests.Handlers.GovernanceAccounts;

public sealed class CreateGovernanceActionHandlerTests
{
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();
    private readonly Mock<IGovernanceActionRepository> _actionRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private CreateGovernanceActionHandler CreateHandler()
        => new(_accountRepoMock.Object, _actionRepoMock.Object, _mapper);

    private static GovernanceAccount MakeAccount(long id, bool isActive = true, string role = "USER")
        => new() { GovernanceAccountId = id, UserId = id * 10, GovernanceRole = role, IsActive = isActive };

    [Fact]
    public async Task Handle_SuspendsAccount_WhenActionTypeIsSuspend()
    {
        var target = MakeAccount(2);
        var performer = MakeAccount(1, role: "ADMIN");

        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(performer);
        _accountRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _actionRepoMock.Setup(r => r.AddAsync(It.IsAny<GovernanceAction>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _actionRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var command = new CreateGovernanceActionCommand(2, 1, "SUSPEND", "Policy violation", null);
        await CreateHandler().Handle(command, CancellationToken.None);

        Assert.False(target.IsActive);
    }

    [Fact]
    public async Task Handle_ReturnsDto_WhenMuteApplied()
    {
        var target = MakeAccount(2);
        var performer = MakeAccount(1, role: "ADMIN");

        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(performer);
        _accountRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _actionRepoMock.Setup(r => r.AddAsync(It.IsAny<GovernanceAction>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _actionRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var command = new CreateGovernanceActionCommand(2, 1, "MUTE", "Spamming", DateTime.UtcNow.AddDays(7));
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        Assert.Equal("MUTE", result.ActionType);
        Assert.True(target.IsActive); // MUTE does not deactivate
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenTargetMissing()
    {
        _accountRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((GovernanceAccount?)null);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeAccount(1));

        var command = new CreateGovernanceActionCommand(99, 1, "MUTE", "Reason", null);
        await Assert.ThrowsAsync<GovernanceAccountNotFoundException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenAlreadySuspended()
    {
        var target = MakeAccount(2, isActive: false);
        var performer = MakeAccount(1, role: "ADMIN");

        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(performer);

        var command = new CreateGovernanceActionCommand(2, 1, "SUSPEND", "Again", null);
        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenSelfAction()
    {
        var admin = MakeAccount(1, role: "ADMIN");
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(admin);

        var command = new CreateGovernanceActionCommand(1, 1, "MUTE", "Self mute", null);
        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsArgumentException_WhenActionTypeInvalid()
    {
        var target = MakeAccount(2);
        var performer = MakeAccount(1);

        _accountRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(target);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(performer);

        var command = new CreateGovernanceActionCommand(2, 1, "INVALID_ACTION", "Reason", null);
        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }
}
