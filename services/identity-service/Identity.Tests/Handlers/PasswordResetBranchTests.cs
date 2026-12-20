using Identity.Application.Features.Commands.Auth.ResetPassword;
using Identity.Application.Features.Commands.Auth.RequestPasswordRecovery;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Moq;

namespace Identity.Tests.Handlers;

public sealed class PasswordResetBranchTests
{
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<IStaffRepository> staff = new();
    private readonly Mock<IAuthTokenRepository> tokens = new();
    private readonly Mock<IUserSessionRepository> sessions = new();
    private readonly Mock<IPasswordHasher> hasher = new();
    private readonly Mock<IJwtTokenGenerator> jwt = new();
    private readonly Mock<ITwoFactorService> twoFactor = new();
    private readonly Mock<IEmailService> email = new();
    private readonly User user = new() { UserId = 42, Email = "user@test.local", AccountStatus = "ACTIVE" };
    private readonly Staff employee = new() { StaffId = 24, Email = "staff@test.local", AccountStatus = "ACTIVE" };
    private readonly AuthToken token = new() { UserId = 42, StaffId = 24, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
    private static ResetPasswordCommand Command => new(" user@test.local ", " reset-token ", "NewPassword@123", "NewPassword@123");

    private ResetPasswordCommandHandler Handler => new(users.Object, tokens.Object, sessions.Object, hasher.Object, jwt.Object, staff.Object);

    public PasswordResetBranchTests()
    {
        jwt.Setup(x => x.HashToken("reset-token")).Returns("hash");
        tokens.Setup(x => x.GetByTokenHashAsync("hash", AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>())).ReturnsAsync(token);
        users.Setup(x => x.GetByNormalizedEmailAsync("USER@TEST.LOCAL", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        sessions.Setup(x => x.GetActiveSessionsByUserIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(new List<UserSession>());
        sessions.Setup(x => x.GetActiveSessionsByStaffIdAsync(24, It.IsAny<CancellationToken>())).ReturnsAsync(new List<UserSession>());
        hasher.Setup(x => x.HashPassword(Command.NewPassword)).Returns("new-hash");
    }

    [Theory]
    [InlineData(false, "missing")]
    [InlineData(false, "deleted")]
    [InlineData(false, "suspended")]
    [InlineData(true, "deleted")]
    [InlineData(true, "suspended")]
    public async Task Ineligible_accounts_cannot_reset_password(bool isStaff, string condition)
    {
        if (isStaff) staff.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        if (condition == "missing") users.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        if (condition == "deleted") { user.DeletedAt = DateTime.UtcNow; employee.DeletedAt = DateTime.UtcNow; }
        if (condition == "suspended") { user.AccountStatus = "SUSPENDED"; employee.AccountStatus = "SUSPENDED"; }
        if (condition == "suspended") await Assert.ThrowsAsync<ForbiddenException>(() => Handler.Handle(Command, default));
        else await Assert.ThrowsAsync<NotFoundException>(() => Handler.Handle(Command, default));
        hasher.Verify(x => x.HashPassword(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(false, "missing")]
    [InlineData(false, "expired")]
    [InlineData(false, "used")]
    [InlineData(false, "revoked")]
    [InlineData(false, "wrong-owner")]
    [InlineData(false, "attempts")]
    [InlineData(true, "missing")]
    [InlineData(true, "expired")]
    [InlineData(true, "used")]
    [InlineData(true, "revoked")]
    [InlineData(true, "wrong-owner")]
    [InlineData(true, "attempts")]
    public async Task Invalid_tokens_never_change_password(bool isStaff, string condition)
    {
        if (isStaff) staff.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        switch (condition)
        {
            case "missing": tokens.Setup(x => x.GetByTokenHashAsync("hash", AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>())).ReturnsAsync((AuthToken?)null); break;
            case "expired": token.ExpiresAt = DateTime.UtcNow.AddMinutes(-1); break;
            case "used": token.UsedAt = DateTime.UtcNow; break;
            case "revoked": token.RevokedAt = DateTime.UtcNow; break;
            case "wrong-owner": token.UserId = 999; token.StaffId = 999; break;
            case "attempts": token.AttemptCount = 5; break;
        }
        await Assert.ThrowsAsync<UnauthorizedException>(() => Handler.Handle(Command, default));
        hasher.Verify(x => x.HashPassword(It.IsAny<string>()), Times.Never);
        if (condition == "attempts")
        {
            Assert.NotNull(token.RevokedAt);
            tokens.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Reset_updates_credentials_verification_and_revokes_all_sessions(bool isStaff, bool verified)
    {
        var verifiedAt = new DateTime(2025, 1, 1);
        user.EmailVerifiedAt = employee.EmailVerifiedAt = verified ? verifiedAt : null;
        user.PasswordHash = employee.PasswordHash = verified ? "old-hash" : null;
        user.FailedLoginCount = employee.FailedLoginCount = 3;
        user.LockedUntil = employee.LockedUntil = DateTime.UtcNow.AddMinutes(5);
        var active = new List<UserSession> { new() { SessionId = 1 }, new() { SessionId = 2 } };
        if (isStaff)
        {
            staff.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
            sessions.Setup(x => x.GetActiveSessionsByStaffIdAsync(24, It.IsAny<CancellationToken>())).ReturnsAsync(active);
        }
        else sessions.Setup(x => x.GetActiveSessionsByUserIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(active);
        var result = await Handler.Handle(Command, default);
        Assert.True(result.Success);
        Assert.Equal("new-hash", isStaff ? employee.PasswordHash : user.PasswordHash);
        Assert.Equal(1, isStaff ? employee.TokenVersion : user.TokenVersion);
        Assert.Equal(0, isStaff ? employee.FailedLoginCount : user.FailedLoginCount);
        Assert.Null(isStaff ? employee.LockedUntil : user.LockedUntil);
        Assert.NotNull(token.UsedAt);
        Assert.All(active, s => { Assert.NotNull(s.RevokedAt); Assert.Equal(RevokeReasons.PasswordReset, s.RevokeReason); });
        Assert.NotNull(isStaff ? employee.EmailVerifiedAt : user.EmailVerifiedAt);
        if (verified) Assert.Equal(verifiedAt, isStaff ? employee.EmailVerifiedAt : user.EmailVerifiedAt);
        else Assert.Equal("VERIFIED", isStaff ? employee.VerificationStatus : user.VerificationStatus);
        sessions.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        if (isStaff) users.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Staff_cannot_reuse_current_password()
    {
        staff.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        employee.PasswordHash = "old";
        hasher.Setup(x => x.VerifyPassword(Command.NewPassword, "old")).Returns(true);
        var error = await Assert.ThrowsAsync<IdentityValidationException>(() => Handler.Handle(Command, default));
        Assert.Contains("NewPassword", error.Errors.Keys);
        Assert.Null(token.UsedAt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Recovery_revokes_previous_tokens_and_sends_new_token(bool isStaff)
    {
        var previous = new List<AuthToken> { new(), new() };
        if (isStaff) staff.Setup(x => x.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        tokens.Setup(x => x.GetActiveTokensByUserIdAsync(42, AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>())).ReturnsAsync(previous);
        tokens.Setup(x => x.GetActiveTokensByStaffIdAsync(24, AuthTokenTypes.PasswordReset, It.IsAny<CancellationToken>())).ReturnsAsync(previous);
        twoFactor.Setup(x => x.GeneratePasswordResetOtp()).Returns(("plain", "hashed"));
        var handler = new RequestPasswordRecoveryCommandHandler(users.Object, tokens.Object, twoFactor.Object, email.Object, staff.Object);
        var before = DateTime.UtcNow;
        var result = await handler.Handle(new(" user@test.local ", "127.0.0.1"), default);
        Assert.Equal("plain", result.DevResetToken);
        Assert.All(previous, t => Assert.NotNull(t.RevokedAt));
        tokens.Verify(x => x.AddAsync(It.Is<AuthToken>(t => t.TokenHash == "hashed" && t.RequestedIpAddress == "127.0.0.1" && t.ExpiresAt > before.AddMinutes(14) && (isStaff ? t.StaffId == 24 && t.UserId == null : t.UserId == 42 && t.StaffId == null)), It.IsAny<CancellationToken>()), Times.Once);
        email.Verify(x => x.SendPasswordResetEmailAsync(isStaff ? employee.Email : user.Email, "plain", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("deleted")]
    [InlineData("suspended")]
    public async Task Recovery_does_not_disclose_ineligible_accounts(string condition)
    {
        if (condition == "deleted") user.DeletedAt = DateTime.UtcNow;
        else user.AccountStatus = "SUSPENDED";
        var handler = new RequestPasswordRecoveryCommandHandler(users.Object, tokens.Object, twoFactor.Object, email.Object, staff.Object);
        var result = await handler.Handle(new(" user@test.local "), default);
        Assert.Null(result.DevResetToken);
        Assert.Contains("If an account", result.Message);
        email.Verify(x => x.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
