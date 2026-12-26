using Moq;
using Identity.Application.Features.Commands.Auth.ProcessLegacyTwoFactor;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class ProcessLegacyTwoFactorCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IUserDeviceRepository> _deviceRepoMock = new();
    private readonly Mock<IAuthTokenRepository> _tokenRepoMock = new();
    private readonly Mock<ILoginAttemptRepository> _attemptRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly Mock<ITwoFactorService> _twoFactorMock = new();

    private readonly ProcessLegacyTwoFactorCommandHandler _handler;

    public ProcessLegacyTwoFactorCommandHandlerTests()
    {
        _handler = new ProcessLegacyTwoFactorCommandHandler(
            _userRepoMock.Object,
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _tokenRepoMock.Object,
            _attemptRepoMock.Object,
            _hasherMock.Object,
            _jwtMock.Object,
            _twoFactorMock.Object
        );
    }

    [Fact]
    public async Task Handle_ValidTotpCode_MarksTokenUsed_ReturnsTokens()
    {
        // Arrange
        var challengeToken = new AuthToken
        {
            AuthTokenId = 1,
            UserId = 10,
            TokenType = AuthTokenTypes.TwoFactorChallenge,
            TokenHash = "hashed-2fa-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(3),
            AttemptCount = 0
        };

        var user = new User
        {
            UserId = 10,
            Email = "admin2fa@fhub.com.vn",
            TwoFactorMethod = TwoFactorMethods.Totp,
            TwoFactorSecretEncrypted = "JBSWY3DPEHPK3PXP",
            AccountStatus = AccountStatusConstants.Active
        };

        _jwtMock.Setup(j => j.HashToken("plain-token")).Returns("hashed-2fa-token");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("hashed-2fa-token", AuthTokenTypes.TwoFactorChallenge, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challengeToken);
        _userRepoMock.Setup(u => u.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _twoFactorMock.Setup(t => t.ValidateTotpCode("JBSWY3DPEHPK3PXP", "123456"))
            .Returns(true);
        _userRepoMock.Setup(u => u.GetRolesByUserIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Admin });
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt-token");

        var command = new ProcessLegacyTwoFactorCommand("plain-token", "123456", TrustDevice: true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.RequiresTwoFactor);
        Assert.Equal("jwt-token", result.AccessToken);
        Assert.NotNull(challengeToken.UsedAt); // Marked used!
        _sessionRepoMock.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
        _tokenRepoMock.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Handle_InvalidChallengeToken_ThrowsUnauthorizedException()
    {
        _jwtMock.Setup(j => j.HashToken(It.IsAny<string>())).Returns("non-existent-hash");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("non-existent-hash", AuthTokenTypes.TwoFactorChallenge, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuthToken?)null);

        var command = new ProcessLegacyTwoFactorCommand("invalid-token", "123456");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Contains("Invalid or expired", ex.Message);
    }

    [Fact]
    public async Task Handle_WrongCode_IncrementsAttempts_ThrowsUnauthorizedWithRemainingCount()
    {
        var challengeToken = new AuthToken
        {
            AuthTokenId = 2,
            UserId = 11,
            TokenType = AuthTokenTypes.TwoFactorChallenge,
            TokenHash = "hash",
            ExpiresAt = DateTime.UtcNow.AddMinutes(3),
            AttemptCount = 1
        };

        var user = new User
        {
            UserId = 11,
            Email = "user@fhub.com.vn",
            TwoFactorMethod = TwoFactorMethods.Totp,
            TwoFactorSecretEncrypted = "SECRET",
            AccountStatus = AccountStatusConstants.Active
        };

        _jwtMock.Setup(j => j.HashToken("plain-token")).Returns("hash");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("hash", AuthTokenTypes.TwoFactorChallenge, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challengeToken);
        _userRepoMock.Setup(u => u.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _twoFactorMock.Setup(t => t.ValidateTotpCode("SECRET", "999999"))
            .Returns(false);

        var command = new ProcessLegacyTwoFactorCommand("plain-token", "999999");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Equal(2, challengeToken.AttemptCount);
        Assert.Contains("3 attempt(s) remaining", ex.Message);
    }

    [Fact]
    public async Task Handle_MaxAttemptsExceeded_RevokesToken_ThrowsUnauthorized()
    {
        var challengeToken = new AuthToken
        {
            AuthTokenId = 3,
            UserId = 12,
            TokenType = AuthTokenTypes.TwoFactorChallenge,
            TokenHash = "hash",
            ExpiresAt = DateTime.UtcNow.AddMinutes(3),
            AttemptCount = 5 // Maxed out
        };

        _jwtMock.Setup(j => j.HashToken("plain-token")).Returns("hash");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("hash", AuthTokenTypes.TwoFactorChallenge, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challengeToken);

        var command = new ProcessLegacyTwoFactorCommand("plain-token", "123456");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.NotNull(challengeToken.RevokedAt);
        Assert.Contains("Maximum two-factor verification attempts exceeded", ex.Message);
    }
}
