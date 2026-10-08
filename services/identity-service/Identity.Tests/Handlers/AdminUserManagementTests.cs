using Moq;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.DeleteUserAccount;
using Identity.Application.Features.Commands.UpdateUserAccountStatus;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Handlers;

public class AdminUserManagementTests
{
    private readonly Mock<IUserRepository> _userRepoMock;

    public AdminUserManagementTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
    }

    [Fact]
    public async Task UpdateAccountStatus_ValidSuspend_UpdatesStatusAndRevokesSessions()
    {
        // Arrange
        var userId = 10;
        var user = new User { UserId = userId, AccountStatus = AccountStatusConstants.Active };
        var detailDto = new UserDetailDto { UserId = userId, AccountStatus = AccountStatusConstants.Suspended };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
            
        _userRepoMock.Setup(r => r.GetUserDetailAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detailDto);

        var handler = new UpdateUserAccountStatusCommandHandler(_userRepoMock.Object);
        var command = new UpdateUserAccountStatusCommand(userId, AccountStatusConstants.Suspended, "Spamming", 1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AccountStatusConstants.Suspended, result.AccountStatus);

        _userRepoMock.Verify(r => r.UpdateAccountStatusAsync(
            userId, AccountStatusConstants.Suspended, "Spamming", ChangeSourceConstants.AdminAction, 1, It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAccountStatus_AlreadyDeleted_ThrowsConflictException()
    {
        // Arrange
        var userId = 10;
        var user = new User { UserId = userId, AccountStatus = AccountStatusConstants.Deleted };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var handler = new UpdateUserAccountStatusCommandHandler(_userRepoMock.Object);
        var command = new UpdateUserAccountStatusCommand(userId, AccountStatusConstants.Suspended, "Reason", 1);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteUserAccount_ValidUser_SoftDeletes()
    {
        // Arrange
        var userId = 10;
        var user = new User { UserId = userId, AccountStatus = AccountStatusConstants.Active };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
            
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        var handler = new DeleteUserAccountCommandHandler(_userRepoMock.Object);
        var command = new DeleteUserAccountCommand(userId, "Violated TOS", 1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        
        _userRepoMock.Verify(r => r.SoftDeleteAsync(
            userId, "Violated TOS", 1, It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteUserAccount_SelfDeleteAdmin_ThrowsForbiddenException()
    {
        // Arrange
        var handler = new DeleteUserAccountCommandHandler(_userRepoMock.Object);
        var command = new DeleteUserAccountCommand(1, "Delete myself", 1); // target 1, actor 1

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteUserAccount_LastRemainingAdmin_ThrowsConflictException()
    {
        // Arrange
        var userId = 2; // target
        var user = new User { UserId = userId, AccountStatus = AccountStatusConstants.Active };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
            
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Admin });

        _userRepoMock.Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Only 1 admin left

        var handler = new DeleteUserAccountCommandHandler(_userRepoMock.Object);
        var command = new DeleteUserAccountCommand(userId, "Reason", 99); // actor is someone else (e.g. system)

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("last remaining active Administrator", ex.Message);
    }
}
