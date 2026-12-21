using Moq;
using Identity.Application.Features.Queries.Auth.GetActiveSessionsAndDevices;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class GetActiveSessionsAndDevicesQueryHandlerTests
{
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IUserDeviceRepository> _deviceRepoMock = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();

    private readonly GetActiveSessionsAndDevicesQueryHandler _handler;

    public GetActiveSessionsAndDevicesQueryHandlerTests()
    {
        _handler = new GetActiveSessionsAndDevicesQueryHandler(
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _userRepoMock.Object
        );
    }

    [Fact]
    public async Task Handle_UserViewsOwnSessions_ReturnsPagedResultsWithDevice()
    {
        var user = new User { UserId = 50, AccountStatus = AccountStatusConstants.Active };
        var device = new UserDevice
        {
            DeviceId = 10,
            UserId = 50,
            DeviceFingerprint = "fp-1",
            DeviceName = "Chrome on Windows",
            Browser = "Chrome",
            OperatingSystem = "Windows"
        };
        var sessions = new List<UserSession>
        {
            new()
            {
                SessionId = 1,
                UserId = 50,
                DeviceId = 10,
                RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(5),
                LastActiveAt = DateTime.UtcNow
            }
        };

        _userRepoMock.Setup(u => u.GetByIdAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _sessionRepoMock.Setup(s => s.GetSessionsPagedAsync(50, true, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((sessions, 1));
        _deviceRepoMock.Setup(d => d.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);

        var query = new GetActiveSessionsAndDevicesQuery(
            CurrentUserId: 50,
            CurrentUserRoles: new[] { RoleConstants.Student },
            CurrentSessionId: 1
        );

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Single(result.Data!.Items);
        var sessionDto = result.Data.Items[0];
        Assert.Equal(1, sessionDto.SessionId);
        Assert.True(sessionDto.IsCurrentSession); // Matches currentSessionId!
        Assert.NotNull(sessionDto.Device);
        Assert.Equal("Chrome on Windows", sessionDto.Device.DeviceName);
    }

    [Fact]
    public async Task Handle_AdminViewsOtherUserSessions_Allowed()
    {
        var targetUser = new User { UserId = 99, AccountStatus = AccountStatusConstants.Active };
        var sessions = new List<UserSession>
        {
            new() { SessionId = 5, UserId = 99, DeviceId = 20, RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(1) }
        };

        _userRepoMock.Setup(u => u.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetUser);
        _sessionRepoMock.Setup(s => s.GetSessionsPagedAsync(99, true, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((sessions, 1));

        var query = new GetActiveSessionsAndDevicesQuery(
            CurrentUserId: 1, // Admin
            CurrentUserRoles: new[] { RoleConstants.Admin },
            TargetUserId: 99
        );

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Single(result.Data!.Items);
        Assert.Equal(99, result.Data.Items[0].UserId);
    }

    [Fact]
    public async Task Handle_NonAdminViewsOtherUserSessions_ThrowsForbiddenException()
    {
        var query = new GetActiveSessionsAndDevicesQuery(
            CurrentUserId: 50,
            CurrentUserRoles: new[] { RoleConstants.Student },
            TargetUserId: 99 // Target is another user!
        );

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => _handler.Handle(query, CancellationToken.None));
        Assert.Contains("administrators", ex.Message);
    }
}
