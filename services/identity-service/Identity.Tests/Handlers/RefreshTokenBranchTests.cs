using Identity.Application.Features.Commands.Auth.ProcessRefreshToken;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Moq;

namespace Identity.Tests.Handlers;

public sealed class RefreshTokenBranchTests
{
    private readonly Mock<IUserSessionRepository> sessions = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<IStaffRepository> staff = new();
    private readonly Mock<IJwtTokenGenerator> jwt = new();
    private readonly UserSession session = new() { SessionId = 9, RefreshTokenHash = "old-hash", RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(1), IpAddress = "old-ip", UserAgent = "old-agent" };
    private ProcessRefreshTokenCommandHandler Handler => new(sessions.Object, users.Object, staff.Object, jwt.Object);

    public RefreshTokenBranchTests()
    {
        jwt.Setup(x => x.HashToken("old")).Returns("old-hash");
        jwt.Setup(x => x.GenerateRefreshToken()).Returns(("new", "new-hash"));
        jwt.SetupGet(x => x.AccessTokenExpirationSeconds).Returns(900);
        sessions.Setup(x => x.GetByRefreshTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(session);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_token_is_rejected_before_repository_access(string? token)
    {
        await Assert.ThrowsAsync<IdentityValidationException>(() => Handler.Handle(new(token!), default));
        sessions.Verify(x => x.GetByRefreshTokenHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("ownerless")]
    public async Task Invalid_sessions_do_not_issue_tokens(string condition)
    {
        if (condition == "missing") sessions.Setup(x => x.GetByRefreshTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync((UserSession?)null);
        if (condition == "revoked") session.RevokedAt = DateTime.UtcNow;
        if (condition == "expired") session.RefreshTokenExpiresAt = DateTime.UtcNow.AddSeconds(-1);
        await Assert.ThrowsAsync<UnauthorizedException>(() => Handler.Handle(new("old"), default));
        jwt.Verify(x => x.GenerateRefreshToken(), Times.Never);
    }

    [Theory]
    [InlineData(false, "missing")]
    [InlineData(false, "deleted")]
    [InlineData(false, "suspended")]
    [InlineData(true, "missing")]
    [InlineData(true, "deleted")]
    [InlineData(true, "suspended")]
    public async Task Ineligible_owner_revokes_session_and_persists_revocation(bool isStaff, string condition)
    {
        if (isStaff)
        {
            session.StaffId = 24;
            staff.Setup(x => x.GetByIdAsync(24, It.IsAny<CancellationToken>())).ReturnsAsync(condition == "missing" ? null : new Staff { StaffId = 24, AccountStatus = condition == "suspended" ? "SUSPENDED" : "ACTIVE", DeletedAt = condition == "deleted" ? DateTime.UtcNow : null });
        }
        else
        {
            session.UserId = 42;
            users.Setup(x => x.GetByIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(condition == "missing" ? null : new User { UserId = 42, AccountStatus = condition == "suspended" ? "SUSPENDED" : "ACTIVE", DeletedAt = condition == "deleted" ? DateTime.UtcNow : null });
        }
        await Assert.ThrowsAsync<UnauthorizedException>(() => Handler.Handle(new("old"), default));
        Assert.NotNull(session.RevokedAt);
        sessions.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        jwt.Verify(x => x.GenerateRefreshToken(), Times.Never);
    }

    [Theory]
    [InlineData(false, null, null)]
    [InlineData(false, "Student", "new-ip")]
    [InlineData(true, null, null)]
    [InlineData(true, "CommunityModerator", "new-ip")]
    public async Task Valid_refresh_rotates_token_preserves_or_updates_client_and_resolves_roles(bool isStaff, string? role, string? ip)
    {
        if (isStaff)
        {
            session.StaffId = 24;
            staff.Setup(x => x.GetByIdAsync(24, It.IsAny<CancellationToken>())).ReturnsAsync(new Staff { StaffId = 24, Email = "staff@test.local", StaffCode = "STAFF24" });
            staff.Setup(x => x.GetRoleCodeByStaffIdAsync(24, It.IsAny<CancellationToken>())).ReturnsAsync(role);
            jwt.Setup(x => x.GenerateAccessTokenForStaff(It.IsAny<Staff>(), It.IsAny<IEnumerable<string>>(), 9)).Returns("access");
        }
        else
        {
            session.UserId = 42;
            users.Setup(x => x.GetByIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(new User { UserId = 42, Email = "user@test.local", AccountStatus = "ACTIVE" });
            users.Setup(x => x.GetRolesByUserIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(role == null ? new List<string>() : new List<string> { role });
            jwt.Setup(x => x.GenerateAccessToken(It.IsAny<User>(), It.IsAny<IEnumerable<string>>(), 9)).Returns("access");
        }
        var result = await Handler.Handle(new(" old ", ip, ip == null ? " " : "new-agent"), default);
        Assert.Equal("new", result.RefreshToken);
        Assert.Equal("access", result.AccessToken);
        Assert.Equal(900, result.ExpiresInSeconds);
        Assert.Equal(9, result.SessionId);
        Assert.Equal(isStaff, result.User!.IsStaff);
        Assert.Equal("new-hash", session.RefreshTokenHash);
        Assert.Equal(ip ?? "old-ip", session.IpAddress);
        Assert.Equal(ip == null ? "old-agent" : "new-agent", session.UserAgent);
        Assert.InRange(session.RefreshTokenExpiresAt, DateTime.UtcNow.AddDays(6), DateTime.UtcNow.AddDays(8));
        sessions.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
