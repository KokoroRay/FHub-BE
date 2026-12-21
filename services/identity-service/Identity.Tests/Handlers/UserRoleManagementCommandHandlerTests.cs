using Moq;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.Users.AssignUserRole;
using Identity.Application.Features.Commands.Users.RevokeUserRole;
using Identity.Application.Features.Queries.Users.GetUserRoles;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Handlers;

public class UserRoleManagementCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock;

    public UserRoleManagementCommandHandlerTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
    }

    [Fact]
    public async Task AssignUserRole_ValidCommunityModerator_AssignsAndResolvesInheritedStudentRole()
    {
        // Arrange
        var user = new User
        {
            UserId = 10,
            Email = "student@fpt.edu.vn",
            StudentCode = "HE163421",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // After assignment, repository returns CommunityModerator
        _userRepoMock
            .Setup(r => r.GetRolesByUserIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.CommunityModerator });

        var handler = new AssignUserRoleCommandHandler(_userRepoMock.Object);
        var command = new AssignUserRoleCommand(10, RoleConstants.CommunityModerator);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.UserId);
        Assert.Contains(RoleConstants.CommunityModerator, result.DirectRoles);
        // Inherited role check
        Assert.Contains(RoleConstants.CommunityModerator, result.EffectiveRoles);
        Assert.Contains(RoleConstants.Student, result.EffectiveRoles);

        _userRepoMock.Verify(r => r.AssignRoleAsync(10, RoleConstants.CommunityModerator, It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AssignUserRole_InvalidRole_ThrowsIdentityValidationException()
    {
        // Arrange
        var handler = new AssignUserRoleCommandHandler(_userRepoMock.Object);
        var command = new AssignUserRoleCommand(10, "SUPER_HACKER");

        // Act & Assert
        await Assert.ThrowsAsync<IdentityValidationException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task AssignUserRole_UserNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _userRepoMock
            .Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var handler = new AssignUserRoleCommandHandler(_userRepoMock.Object);
        var command = new AssignUserRoleCommand(999, RoleConstants.CommunityModerator);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task RevokeUserRole_ValidRole_RevokesSuccessfully()
    {
        // Arrange
        var user = new User
        {
            UserId = 10,
            Email = "student@fpt.edu.vn",
            StudentCode = "HE163421",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // User currently has CommunityModerator and Student
        _userRepoMock
            .SetupSequence(r => r.GetRolesByUserIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.CommunityModerator, RoleConstants.Student })
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        var handler = new RevokeUserRoleCommandHandler(_userRepoMock.Object);
        var command = new RevokeUserRoleCommand(10, RoleConstants.CommunityModerator);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.DoesNotContain(RoleConstants.CommunityModerator, result.DirectRoles);
        Assert.Contains(RoleConstants.Student, result.DirectRoles);

        _userRepoMock.Verify(r => r.RevokeRoleAsync(10, RoleConstants.CommunityModerator, It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeUserRole_WhenLastRemainingAdmin_ThrowsConflictException()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Email = "admin@fhub.com.vn",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepoMock
            .Setup(r => r.GetRolesByUserIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Admin });

        _userRepoMock
            .Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Only 1 active admin in the entire system

        var handler = new RevokeUserRoleCommandHandler(_userRepoMock.Object);
        var command = new RevokeUserRoleCommand(1, RoleConstants.Admin);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(command, CancellationToken.None));

        Assert.Contains("last remaining active Administrator", ex.Message);
    }

    [Fact]
    public async Task RevokeUserRole_WhenUserOnlyHasStudentRole_ThrowsConflictException()
    {
        // Arrange
        var user = new User
        {
            UserId = 5,
            Email = "purestudent@fpt.edu.vn",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock
            .Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepoMock
            .Setup(r => r.GetRolesByUserIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        var handler = new RevokeUserRoleCommandHandler(_userRepoMock.Object);
        var command = new RevokeUserRoleCommand(5, RoleConstants.Student);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(command, CancellationToken.None));

        Assert.Contains("Cannot revoke base 'Student' role", ex.Message);
    }

    [Fact]
    public async Task GetUserRoles_WhenUserExists_ReturnsDirectAndEffective()
    {
        // Arrange
        var user = new User
        {
            UserId = 20,
            Email = "alumni@fpt.edu.vn",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock
            .Setup(r => r.GetByIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepoMock
            .Setup(r => r.GetRolesByUserIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Alumni });

        var handler = new GetUserRolesQueryHandler(_userRepoMock.Object);
        var query = new GetUserRolesQuery(20);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Contains(RoleConstants.Alumni, result.DirectRoles);
        Assert.Contains(RoleConstants.Alumni, result.EffectiveRoles);
        Assert.Contains(RoleConstants.Student, result.EffectiveRoles); // Inherited!
    }
}
