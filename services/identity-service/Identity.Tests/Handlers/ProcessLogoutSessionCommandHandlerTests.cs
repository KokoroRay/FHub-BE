using Moq;
using Identity.Application.Features.Commands.Auth.ProcessLogoutSession;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class ProcessLogoutSessionCommandHandlerTests
{
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();

    private readonly ProcessLogoutSessionCommandHandler _handler;

    public ProcessLogoutSessionCommandHandlerTests()
    {
        _handler = new ProcessLogoutSessionCommandHandler(
            _sessionRepoMock.Object,
            _userRepoMock.Object,
            _jwtMock.Object
        );
    }

    [Fact]
    public async Task Handle_LogoutAllDevices_RevokesAllSessions_IncrementsTokenVersion()
    {
        var user = new User { UserId = 30, TokenVersion = 1 };
        var sessions = new List<UserSession>
        {
            new() { SessionId = 1, UserId = 30 },
            new() { SessionId = 2, UserId = 30 }
        };

        _userRepoMock.Setup(u => u.GetByIdAsync(30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _sessionRepoMock.Setup(s => s.GetActiveSessionsByUserIdAsync(30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var command = new ProcessLogoutSessionCommand(30, new[] { RoleConstants.Student }, LogoutAllDevices: true);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(2, user.TokenVersion);
        Assert.All(sessions, s => Assert.NotNull(s.RevokedAt));
        Assert.All(sessions, s => Assert.Equal(RevokeReasons.LogoutAllDevices, s.RevokeReason));
    }

    [Fact]
    public async Task Handle_SingleSession_OwnerRevokes_Success()
    {
        var user = new User { UserId = 31 };
        var session = new UserSession { SessionId = 100, UserId = 31 };

        _userRepoMock.Setup(u => u.GetByIdAsync(31, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _sessionRepoMock.Setup(s => s.GetByIdAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        var command = new ProcessLogoutSessionCommand(31, new[] { RoleConstants.Student }, SessionId: 100);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(session.RevokedAt);
        Assert.Equal(RevokeReasons.UserLogout, session.RevokeReason);
    }

    [Fact]
    public async Task Handle_NonAdmin_RevokingOthersSession_ThrowsForbiddenException()
    {
        var user = new User { UserId = 32 };
        var session = new UserSession { SessionId = 200, UserId = 99 }; // Belongs to user 99!

        _userRepoMock.Setup(u => u.GetByIdAsync(32, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _sessionRepoMock.Setup(s => s.GetByIdAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        var command = new ProcessLogoutSessionCommand(32, new[] { RoleConstants.Student }, SessionId: 200);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Contains("permission", ex.Message);
    }

    [Fact]
    public async Task Handle_Admin_CanRevokeOthersSession()
    {
        var user = new User { UserId = 1 }; // Admin
        var session = new UserSession { SessionId = 300, UserId = 99 };

        _userRepoMock.Setup(u => u.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _sessionRepoMock.Setup(s => s.GetByIdAsync(300, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        var command = new ProcessLogoutSessionCommand(1, new[] { RoleConstants.Admin }, SessionId: 300);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(session.RevokedAt);
        Assert.Equal(RevokeReasons.AdminRevoked, session.RevokeReason);
    }
}
