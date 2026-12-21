using Moq;
using Identity.Application.Features.Commands.Auth.RequestPasswordRecovery;
using Identity.Application.Features.Commands.Auth.ResetPassword;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class PasswordRecoveryAndResetCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IAuthTokenRepository> _tokenRepoMock = new();
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly Mock<ITwoFactorService> _twoFactorMock = new();
    private readonly Mock<IEmailService> _emailMock = new();

    private readonly RequestPasswordRecoveryCommandHandler _recoveryHandler;
    private readonly ResetPasswordCommandHandler _resetHandler;

    public PasswordRecoveryAndResetCommandHandlerTests()
    {
        _recoveryHandler = new RequestPasswordRecoveryCommandHandler(
            _userRepoMock.Object,
            _tokenRepoMock.Object,
            _twoFactorMock.Object,
            _emailMock.Object
        );

        _resetHandler = new ResetPasswordCommandHandler(
            _userRepoMock.Object,
            _tokenRepoMock.Object,
            _sessionRepoMock.Object,
            _hasherMock.Object,
            _jwtMock.Object
        );
    }

    [Fact]
    public async Task RequestRecovery_ValidEmail_CreatesResetTokenAndSendsEmail()
    {
        var user = new User
        {
            UserId = 40,
            Email = "user@fhub.com.vn",
            NormalizedEmail = "USER@FHUB.COM.VN",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock.Setup(u => u.GetByNormalizedEmailAsync("USER@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _tokenRepoMock.Setup(t => t.GetActiveTokensByUserIdAsync(40, AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AuthToken>());
        _twoFactorMock.Setup(t => t.GeneratePasswordResetOtp())
            .Returns(("plain-reset-token", "hashed-reset-token"));

        var command = new RequestPasswordRecoveryCommand("user@fhub.com.vn");

        var result = await _recoveryHandler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("plain-reset-token", result.DevResetToken);
        _tokenRepoMock.Verify(t => t.AddAsync(It.Is<AuthToken>(tok => tok.TokenType == AuthTokenTypes.PasswordReset), It.IsAny<CancellationToken>()), Times.Once);
        _emailMock.Verify(e => e.SendPasswordResetEmailAsync("user@fhub.com.vn", "plain-reset-token", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RequestRecovery_NonExistentEmail_AntiEnumeration_ReturnsSuccessWithoutSendingEmail()
    {
        _userRepoMock.Setup(u => u.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var command = new RequestPasswordRecoveryCommand("unknown@fhub.com.vn");

        var result = await _recoveryHandler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("If an account with this email exists", result.Message);
        _tokenRepoMock.Verify(t => t.AddAsync(It.IsAny<AuthToken>(), It.IsAny<CancellationToken>()), Times.Never);
        _emailMock.Verify(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_UpdatesPasswordAndRevokesSessions()
    {
        var user = new User
        {
            UserId = 41,
            Email = "reset@fhub.com.vn",
            NormalizedEmail = "RESET@FHUB.COM.VN",
            PasswordHash = "old-pw-hash",
            AccountStatus = AccountStatusConstants.Active,
            TokenVersion = 1
        };

        var resetToken = new AuthToken
        {
            AuthTokenId = 5,
            UserId = 41,
            TokenType = AuthTokenTypes.PasswordReset,
            TokenHash = "hash-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            AttemptCount = 0
        };

        var sessions = new List<UserSession>
        {
            new() { SessionId = 50, UserId = 41 }
        };

        _userRepoMock.Setup(u => u.GetByNormalizedEmailAsync("RESET@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _jwtMock.Setup(j => j.HashToken("valid-token")).Returns("hash-token");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("hash-token", AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetToken);
        _hasherMock.Setup(h => h.VerifyPassword("NewPassword@123", "old-pw-hash")).Returns(false);
        _hasherMock.Setup(h => h.HashPassword("NewPassword@123")).Returns("new-pw-hash");
        _sessionRepoMock.Setup(s => s.GetActiveSessionsByUserIdAsync(41, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var command = new ResetPasswordCommand("reset@fhub.com.vn", "valid-token", "NewPassword@123", "NewPassword@123");

        var result = await _resetHandler.Handle(command, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("new-pw-hash", user.PasswordHash);
        Assert.Equal(2, user.TokenVersion); // Incremented!
        Assert.NotNull(resetToken.UsedAt);  // Token consumed!
        Assert.All(sessions, s => Assert.Equal(RevokeReasons.PasswordReset, s.RevokeReason)); // All sessions revoked!
    }

    [Fact]
    public async Task ResetPassword_SameAsOldPassword_ThrowsValidationException()
    {
        var user = new User
        {
            UserId = 42,
            Email = "reset@fhub.com.vn",
            NormalizedEmail = "RESET@FHUB.COM.VN",
            PasswordHash = "same-pw-hash",
            AccountStatus = AccountStatusConstants.Active
        };

        var resetToken = new AuthToken
        {
            AuthTokenId = 6,
            UserId = 42,
            TokenType = AuthTokenTypes.PasswordReset,
            TokenHash = "hash-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };

        _userRepoMock.Setup(u => u.GetByNormalizedEmailAsync("RESET@FHUB.COM.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _jwtMock.Setup(j => j.HashToken("valid-token")).Returns("hash-token");
        _tokenRepoMock.Setup(t => t.GetByTokenHashAsync("hash-token", AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetToken);
        _hasherMock.Setup(h => h.VerifyPassword("SamePassword@123", "same-pw-hash")).Returns(true); // Same!

        var command = new ResetPasswordCommand("reset@fhub.com.vn", "valid-token", "SamePassword@123", "SamePassword@123");

        var ex = await Assert.ThrowsAsync<IdentityValidationException>(() => _resetHandler.Handle(command, CancellationToken.None));
        Assert.True(ex.Errors.ContainsKey("NewPassword"));
    }
}
