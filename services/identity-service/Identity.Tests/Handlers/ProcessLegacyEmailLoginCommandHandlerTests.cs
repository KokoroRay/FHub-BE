using Moq;
using Identity.Application.Features.Commands.Auth.ProcessLegacyEmailLogin;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class ProcessLegacyEmailLoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IUserDeviceRepository> _deviceRepoMock = new();
    private readonly Mock<IAuthTokenRepository> _tokenRepoMock = new();
    private readonly Mock<ILoginAttemptRepository> _attemptRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly Mock<ITwoFactorService> _twoFactorMock = new();
    private readonly Mock<IEmailService> _emailMock = new();

    private readonly ProcessLegacyEmailLoginCommandHandler _handler;

    public ProcessLegacyEmailLoginCommandHandlerTests()
    {
        _handler = new ProcessLegacyEmailLoginCommandHandler(
            _userRepoMock.Object,
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _tokenRepoMock.Object,
            _attemptRepoMock.Object,
            _hasherMock.Object,
            _jwtMock.Object,
            _twoFactorMock.Object,
            _emailMock.Object
        );
    }

    [Fact]
    public async Task Handle_ValidCredentials_NoTwoFactor_ReturnsTokensAndSession()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Email = "admin@fhub.com.vn",
            NormalizedEmail = "ADMIN@FHUB.COM.VN",
            PasswordHash = "hashed-pw",
            AccountStatus = AccountStatusConstants.Active,
            TwoFactorEnabled = false
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("ADMIN@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasherMock.Setup(h => h.VerifyPassword("Password123!", "hashed-pw"))
            .Returns(true);
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Admin });
        _jwtMock.Setup(j => j.GenerateRefreshToken())
            .Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt-access-token");
        _jwtMock.SetupGet(j => j.AccessTokenExpirationSeconds).Returns(3600);

        var command = new ProcessLegacyEmailLoginCommand("admin@fhub.com.vn", "Password123!");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.RequiresTwoFactor);
        Assert.Equal("jwt-access-token", result.AccessToken);
        Assert.Equal("refresh-plain", result.RefreshToken);
        Assert.Equal(1, result.User?.UserId);
        Assert.Contains(RoleConstants.Admin, result.User!.Roles);
        _sessionRepoMock.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
        _attemptRepoMock.Verify(a => a.AddAsync(It.Is<LoginAttempt>(l => l.IsSuccessful), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UserWithAlumniRole_InheritsStudentRole()
    {
        // Arrange
        var user = new User
        {
            UserId = 2,
            Email = "alumni@fhub.com.vn",
            NormalizedEmail = "ALUMNI@FHUB.COM.VN",
            PasswordHash = "hashed-pw",
            AccountStatus = AccountStatusConstants.Active,
            TwoFactorEnabled = false
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("ALUMNI@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasherMock.Setup(h => h.VerifyPassword("Password123!", "hashed-pw"))
            .Returns(true);
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Alumni });
        _jwtMock.Setup(j => j.GenerateRefreshToken())
            .Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt-access-token");

        var command = new ProcessLegacyEmailLoginCommand("alumni@fhub.com.vn", "Password123!");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result.User);
        Assert.Contains(RoleConstants.Alumni, result.User.Roles);
        Assert.Contains(RoleConstants.Student, result.User.Roles); // Inherited!
    }

    [Fact]
    public async Task Handle_TwoFactorEnabled_ReturnsChallengeTokenAndNoJwt()
    {
        // Arrange
        var user = new User
        {
            UserId = 3,
            Email = "user2fa@fhub.com.vn",
            NormalizedEmail = "USER2FA@FHUB.COM.VN",
            PasswordHash = "hashed-pw",
            AccountStatus = AccountStatusConstants.Active,
            TwoFactorEnabled = true,
            TwoFactorMethod = TwoFactorMethods.Totp
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("USER2FA@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasherMock.Setup(h => h.VerifyPassword("Password123!", "hashed-pw"))
            .Returns(true);
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });
        _twoFactorMock.Setup(t => t.GenerateChallengeToken())
            .Returns(("plain-challenge-token", "hashed-challenge-token"));

        var command = new ProcessLegacyEmailLoginCommand("user2fa@fhub.com.vn", "Password123!");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.RequiresTwoFactor);
        Assert.Equal("plain-challenge-token", result.TwoFactorToken);
        Assert.Equal(TwoFactorMethods.Totp, result.TwoFactorMethod);
        Assert.Null(result.AccessToken);
        Assert.Null(result.RefreshToken);
        _tokenRepoMock.Verify(t => t.AddAsync(It.Is<AuthToken>(tok => tok.TokenType == AuthTokenTypes.TwoFactorChallenge), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UserNotFound_ThrowsUnauthorizedException()
    {
        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var command = new ProcessLegacyEmailLoginCommand("notfound@fhub.com.vn", "Password123!");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Equal("Invalid email or password.", ex.Message);
        _attemptRepoMock.Verify(a => a.AddAsync(It.Is<LoginAttempt>(l => !l.IsSuccessful && l.FailureReason == "USER_NOT_FOUND"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WrongPassword_IncrementsFailedCount_ThrowsUnauthorized()
    {
        var user = new User
        {
            UserId = 4,
            Email = "test@fhub.com.vn",
            NormalizedEmail = "TEST@FHUB.COM.VN",
            PasswordHash = "correct-hash",
            FailedLoginCount = 2,
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("TEST@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasherMock.Setup(h => h.VerifyPassword("WrongPassword", "correct-hash"))
            .Returns(false);

        var command = new ProcessLegacyEmailLoginCommand("test@fhub.com.vn", "WrongPassword");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Equal("Invalid email or password.", ex.Message);
        Assert.Equal(3, user.FailedLoginCount);
        _userRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_5FailedLogins_LocksAccount_ThrowsAccountLockedException()
    {
        var user = new User
        {
            UserId = 5,
            Email = "locked@fhub.com.vn",
            NormalizedEmail = "LOCKED@FHUB.COM.VN",
            PasswordHash = "correct-hash",
            FailedLoginCount = 4,
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("LOCKED@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasherMock.Setup(h => h.VerifyPassword("WrongPassword", "correct-hash"))
            .Returns(false);

        var command = new ProcessLegacyEmailLoginCommand("locked@fhub.com.vn", "WrongPassword");

        var ex = await Assert.ThrowsAsync<AccountLockedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.True(user.IsLockedOut());
        Assert.Equal(5, user.FailedLoginCount);
    }

    [Fact]
    public async Task Handle_SuspendedAccount_ThrowsForbiddenException()
    {
        var user = new User
        {
            UserId = 6,
            Email = "banned@fhub.com.vn",
            NormalizedEmail = "BANNED@FHUB.COM.VN",
            PasswordHash = "correct-hash",
            AccountStatus = AccountStatusConstants.Suspended
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("BANNED@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var command = new ProcessLegacyEmailLoginCommand("banned@fhub.com.vn", "Password123!");

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Contains("SUSPENDED", ex.Message);
    }

    [Fact]
    public async Task Handle_StaffCredentials_Admin_ReturnsTokensAndSession()
    {
        var staffRepoMock = new Mock<IStaffRepository>();
        var handler = new ProcessLegacyEmailLoginCommandHandler(
            _userRepoMock.Object,
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _tokenRepoMock.Object,
            _attemptRepoMock.Object,
            _hasherMock.Object,
            _jwtMock.Object,
            _twoFactorMock.Object,
            _emailMock.Object,
            staffRepoMock.Object
        );

        var staff = new Staff
        {
            StaffId = 10,
            Email = "admin@fhub.com.vn",
            NormalizedEmail = "ADMIN@FHUB.COM.VN",
            PasswordHash = "hashed-pw",
            StaffCode = "STF001",
            AccountStatus = AccountStatusConstants.Active,
            TwoFactorEnabled = false,
            Role = new Role { RoleCode = RoleConstants.Admin, RoleName = "Administrator" }
        };

        staffRepoMock.Setup(r => r.GetByNormalizedEmailAsync("ADMIN@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);
        _hasherMock.Setup(h => h.VerifyPassword("Password123!", "hashed-pw"))
            .Returns(true);
        _jwtMock.Setup(j => j.GenerateRefreshToken())
            .Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessTokenForStaff(staff, It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("admin-access-token");

        var command = new ProcessLegacyEmailLoginCommand("admin@fhub.com.vn", "Password123!", DeviceFingerprint: "staff-pc");
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.RequiresTwoFactor);
        Assert.Equal("admin-access-token", result.AccessToken);
        Assert.NotNull(result.User);
        Assert.Equal(10, result.User.UserId);
        Assert.Contains(RoleConstants.Admin, result.User.Roles);
    }
}
