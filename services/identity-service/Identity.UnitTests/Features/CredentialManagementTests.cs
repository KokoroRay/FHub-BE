using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Features.Auth.Commands.ForgotPassword;
using Identity.Application.Features.Auth.Commands.LoginWithCredentials;
using Identity.Application.Features.Auth.Commands.LoginWithGoogle;
using Identity.Application.Features.Auth.Commands.LogoutSession;
using Identity.Application.Features.Auth.Commands.ResetPassword;
using Identity.Application.Features.Auth.Commands.RevokeSession;
using Identity.Application.Features.Auth.Queries.GetActiveSessions;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.Infrastructure.Security;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Features;

public class CredentialManagementTests
{
    private readonly Mock<IGoogleAuthService> _googleAuthMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<IJwtTokenGenerator> _jwtGeneratorMock;

    public CredentialManagementTests()
    {
        _googleAuthMock = new Mock<IGoogleAuthService>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _jwtGeneratorMock = new Mock<IJwtTokenGenerator>();

        _jwtGeneratorMock.Setup(j => j.GetAccessTokenExpirationMinutes()).Returns(60);
        _jwtGeneratorMock.Setup(j => j.GetRefreshTokenExpirationDays()).Returns(7);
        _jwtGeneratorMock.Setup(j => j.GenerateRefreshToken()).Returns("test-refresh-token-12345");
        _jwtGeneratorMock.Setup(j => j.GenerateResetToken()).Returns("test-reset-token-67890");
        _jwtGeneratorMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>()))
            .Returns("test.jwt.access.token");
    }

    #region Google SSO Login Tests

    [Fact]
    public async Task LoginWithGoogle_NewUser_ShouldAutoProvisionAndIssueTokens()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var studentRole = new Role { RoleId = 1, RoleName = "Student", Description = "Student Role" };
        await context.Roles.AddAsync(studentRole);
        await context.SaveChangesAsync();

        _googleAuthMock.Setup(g => g.ValidateIdTokenAsync("valid-google-token"))
            .ReturnsAsync(new GoogleUserInfo
            {
                GoogleId = "google-123456",
                Email = "student@fpt.edu.vn",
                FullName = "Nguyen Van A",
                EmailVerified = true
            });

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithGoogleCommandHandler(context, _googleAuthMock.Object, authTokenService);

        var request = new GoogleLoginRequest
        {
            IdToken = "valid-google-token",
            DeviceName = "Chrome Windows",
            DeviceType = "Web Browser",
            IpAddress = "192.168.1.10"
        };

        // Act
        var result = await handler.Handle(new LoginWithGoogleCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("test.jwt.access.token");
        result.RefreshToken.Should().Be("test-refresh-token-12345");
        result.User.Email.Should().Be("student@fpt.edu.vn");
        result.User.FullName.Should().Be("Nguyen Van A");
        result.User.Role.Should().Be("Student");

        var createdUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "student@fpt.edu.vn");
        createdUser.Should().NotBeNull();
        createdUser!.GoogleId.Should().Be("google-123456");
        createdUser.EmailVerified.Should().BeTrue();

        var session = await context.ActiveSessions.FirstOrDefaultAsync(s => s.UserId == createdUser.UserId);
        session.Should().NotBeNull();
        session!.DeviceName.Should().Be("Chrome Windows");
        session.IsRevoked.Should().BeFalse();
    }

    [Fact]
    public async Task LoginWithGoogle_ExistingUser_ShouldLinkGoogleIdAndIssueTokens()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleId = 2, RoleName = "Staff", Description = "Staff Role" };
        var user = new User
        {
            UserId = 10,
            Email = "staff@fpt.edu.vn",
            FullName = "Staff Member",
            RoleId = 2,
            Role = role,
            Status = "Active",
            GoogleId = null
        };
        await context.Roles.AddAsync(role);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _googleAuthMock.Setup(g => g.ValidateIdTokenAsync("google-staff-token"))
            .ReturnsAsync(new GoogleUserInfo
            {
                GoogleId = "google-staff-id-99",
                Email = "staff@fpt.edu.vn",
                FullName = "Staff Member",
                EmailVerified = true
            });

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithGoogleCommandHandler(context, _googleAuthMock.Object, authTokenService);

        // Act
        var result = await handler.Handle(new LoginWithGoogleCommand(new GoogleLoginRequest { IdToken = "google-staff-token" }), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.UserId.Should().Be(10);
        result.User.Role.Should().Be("Staff");

        var updatedUser = await context.Users.FindAsync(10);
        updatedUser!.GoogleId.Should().Be("google-staff-id-99");
        updatedUser.EmailVerified.Should().BeTrue();
    }

    [Fact]
    public async Task LoginWithGoogle_SuspendedUser_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User
        {
            UserId = 12,
            Email = "banned@fpt.edu.vn",
            FullName = "Banned User",
            RoleId = 1,
            Status = "Suspended",
            GoogleId = "google-banned-id"
        };
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _googleAuthMock.Setup(g => g.ValidateIdTokenAsync("google-token"))
            .ReturnsAsync(new GoogleUserInfo
            {
                GoogleId = "google-banned-id",
                Email = "banned@fpt.edu.vn",
                FullName = "Banned User",
                EmailVerified = true
            });

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithGoogleCommandHandler(context, _googleAuthMock.Object, authTokenService);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new LoginWithGoogleCommand(new GoogleLoginRequest { IdToken = "google-token" }), CancellationToken.None));
    }

    #endregion

    #region Legacy Credentials Login Tests

    [Fact]
    public async Task LoginWithCredentials_ValidCredentials_ShouldIssueTokensAndRecordSession()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleId = 1, RoleName = "Student", Description = "Student" };
        var user = new User
        {
            UserId = 1,
            Email = "student1@fpt.edu.vn",
            FullName = "Student One",
            PasswordHash = "hashed-secret-password",
            RoleId = 1,
            Role = role,
            Status = "Active"
        };
        await context.Roles.AddAsync(role);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("PlainTextPassword123!", "hashed-secret-password"))
            .Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "student1@fpt.edu.vn",
            Password = "PlainTextPassword123!",
            DeviceName = "MacBook Pro M3",
            DeviceType = "Laptop",
            IpAddress = "10.0.0.5"
        };

        // Act
        var result = await handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("test.jwt.access.token");
        result.RefreshToken.Should().Be("test-refresh-token-12345");
        result.User.Email.Should().Be("student1@fpt.edu.vn");

        var session = await context.ActiveSessions.FirstOrDefaultAsync(s => s.UserId == 1);
        session.Should().NotBeNull();
        session!.DeviceName.Should().Be("MacBook Pro M3");

        var refreshRecord = await context.RefreshTokens.FirstOrDefaultAsync(r => r.UserId == 1);
        refreshRecord.Should().NotBeNull();
        refreshRecord!.Token.Should().Be("test-refresh-token-12345");
    }

    [Fact]
    public async Task LoginWithCredentials_WrongPassword_ShouldThrowInvalidCredentialException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User
        {
            UserId = 1,
            Email = "student@fpt.edu.vn",
            PasswordHash = "hashed-secret-password",
            RoleId = 1,
            Status = "Active"
        };
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("WrongPassword", "hashed-secret-password"))
            .Returns(false);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest { Email = "student@fpt.edu.vn", Password = "WrongPassword" };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCredentialException>(() =>
            handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None));
    }

    [Fact]
    public async Task LoginWithCredentials_UserNotFound_ShouldThrowInvalidCredentialException_AntiEnumeration()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest { Email = "nonexistent@fpt.edu.vn", Password = "AnyPassword" };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidCredentialException>(() =>
            handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None));

        ex.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task LoginWithCredentials_SuspendedUser_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User
        {
            UserId = 5,
            Email = "suspended@fpt.edu.vn",
            PasswordHash = "valid-hash",
            RoleId = 1,
            Status = "Suspended"
        };
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("ValidPassword", "valid-hash"))
            .Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest { Email = "suspended@fpt.edu.vn", Password = "ValidPassword" };

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None));
    }

    #endregion

    #region Forgot & Reset Password Tests

    [Fact]
    public async Task ForgotPassword_UserExists_ShouldGenerateResetToken()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User
        {
            UserId = 7,
            Email = "forgotuser@fpt.edu.vn",
            FullName = "Forgot User",
            RoleId = 1,
            Status = "Active"
        };
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var handler = new ForgotPasswordCommandHandler(context, _jwtGeneratorMock.Object);

        // Act
        var result = await handler.Handle(new ForgotPasswordCommand(new ForgotPasswordRequest { Email = "forgotuser@fpt.edu.vn" }), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ResetToken.Should().Be("test-reset-token-67890");

        var tokenRecord = await context.PasswordResetTokens.FirstOrDefaultAsync(t => t.UserId == 7);
        tokenRecord.Should().NotBeNull();
        tokenRecord!.Token.Should().Be("test-reset-token-67890");
        tokenRecord.IsUsed.Should().BeFalse();
        tokenRecord.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task ForgotPassword_UserDoesNotExist_ShouldReturnGenericMessageWithoutToken_AntiEnumeration()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new ForgotPasswordCommandHandler(context, _jwtGeneratorMock.Object);

        // Act
        var result = await handler.Handle(new ForgotPasswordCommand(new ForgotPasswordRequest { Email = "unknown@fpt.edu.vn" }), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ResetToken.Should().BeNull();
        result.Message.Should().Contain("If your email is registered");
    }

    [Fact]
    public async Task ResetPassword_ValidToken_ShouldUpdatePasswordAndRevokeAllSessionsAndRefreshTokens()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User
        {
            UserId = 20,
            Email = "resetuser@fpt.edu.vn",
            PasswordHash = "old-password-hash",
            RoleId = 1,
            Status = "Active"
        };
        var tokenRecord = new PasswordResetToken
        {
            PasswordResetTokenId = 1,
            UserId = 20,
            Token = "valid-reset-token-abc",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        };
        var session1 = new ActiveSession { SessionId = 1, UserId = 20, SessionToken = "s1", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        var session2 = new ActiveSession { SessionId = 2, UserId = 20, SessionToken = "s2", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        var refreshToken = new RefreshToken { RefreshTokenId = 1, UserId = 20, Token = "rt1", ExpiresAt = DateTime.UtcNow.AddDays(7), IsRevoked = false };

        await context.Users.AddAsync(user);
        await context.PasswordResetTokens.AddAsync(tokenRecord);
        await context.ActiveSessions.AddRangeAsync(session1, session2);
        await context.RefreshTokens.AddAsync(refreshToken);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.HashPassword("NewSecretPassword123!"))
            .Returns("new-hashed-password");

        var handler = new ResetPasswordCommandHandler(context, _passwordHasherMock.Object);

        var request = new ResetPasswordRequest
        {
            Token = "valid-reset-token-abc",
            NewPassword = "NewSecretPassword123!",
            ConfirmPassword = "NewSecretPassword123!"
        };

        // Act
        var result = await handler.Handle(new ResetPasswordCommand(request), CancellationToken.None);

        // Assert
        result.Should().BeTrue();

        var updatedUser = await context.Users.FindAsync(20);
        updatedUser!.PasswordHash.Should().Be("new-hashed-password");

        var updatedToken = await context.PasswordResetTokens.FindAsync(1);
        updatedToken!.IsUsed.Should().BeTrue();

        // Enterprise Security Assertions: All sessions & refresh tokens revoked
        var sessions = await context.ActiveSessions.Where(s => s.UserId == 20).ToListAsync();
        sessions.Should().AllSatisfy(s => s.IsRevoked.Should().BeTrue());

        var refreshTokens = await context.RefreshTokens.Where(rt => rt.UserId == 20).ToListAsync();
        refreshTokens.Should().AllSatisfy(rt => rt.IsRevoked.Should().BeTrue());
    }

    [Fact]
    public async Task ResetPassword_ExpiredToken_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var tokenRecord = new PasswordResetToken
        {
            UserId = 1,
            Token = "expired-token",
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            ExpiresAt = DateTime.UtcNow.AddHours(-1),
            IsUsed = false
        };
        await context.PasswordResetTokens.AddAsync(tokenRecord);
        await context.SaveChangesAsync();

        var handler = new ResetPasswordCommandHandler(context, _passwordHasherMock.Object);

        var request = new ResetPasswordRequest
        {
            Token = "expired-token",
            NewPassword = "Password123!",
            ConfirmPassword = "Password123!"
        };

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new ResetPasswordCommand(request), CancellationToken.None));
    }

    [Fact]
    public async Task ResetPassword_AlreadyUsedToken_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var tokenRecord = new PasswordResetToken
        {
            UserId = 1,
            Token = "used-token",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = true
        };
        await context.PasswordResetTokens.AddAsync(tokenRecord);
        await context.SaveChangesAsync();

        var handler = new ResetPasswordCommandHandler(context, _passwordHasherMock.Object);

        var request = new ResetPasswordRequest
        {
            Token = "used-token",
            NewPassword = "Password123!",
            ConfirmPassword = "Password123!"
        };

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new ResetPasswordCommand(request), CancellationToken.None));
    }

    #endregion

    #region Session Management & Revocation Tests

    [Fact]
    public async Task LogoutSession_WithSessionId_ShouldRevokeSessionAndRefreshToken()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session = new ActiveSession
        {
            SessionId = 5,
            UserId = 10,
            SessionToken = "sess-token-5",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsRevoked = false
        };
        var refreshToken = new RefreshToken
        {
            RefreshTokenId = 1,
            UserId = 10,
            Token = "rf-1",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };
        await context.ActiveSessions.AddAsync(session);
        await context.RefreshTokens.AddAsync(refreshToken);
        await context.SaveChangesAsync();

        var handler = new LogoutSessionCommandHandler(context);

        // Act
        var result = await handler.Handle(new LogoutSessionCommand(UserId: 10, SessionId: 5), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var updatedSession = await context.ActiveSessions.FindAsync(5);
        updatedSession!.IsRevoked.Should().BeTrue();

        var updatedRt = await context.RefreshTokens.FindAsync(1);
        updatedRt!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task GetActiveSessions_ShouldReturnOnlyNonRevokedNonExpiredSessions()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var active1 = new ActiveSession { SessionId = 1, UserId = 1, DeviceName = "iPhone 15", ExpiresAt = DateTime.UtcNow.AddDays(2), IsRevoked = false, LoginAt = DateTime.UtcNow.AddHours(-1) };
        var active2 = new ActiveSession { SessionId = 2, UserId = 1, DeviceName = "Windows PC", ExpiresAt = DateTime.UtcNow.AddDays(3), IsRevoked = false, LoginAt = DateTime.UtcNow };
        var revoked = new ActiveSession { SessionId = 3, UserId = 1, DeviceName = "Old Android", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = true, LoginAt = DateTime.UtcNow.AddDays(-1) };
        var expired = new ActiveSession { SessionId = 4, UserId = 1, DeviceName = "Old iPad", ExpiresAt = DateTime.UtcNow.AddHours(-1), IsRevoked = false, LoginAt = DateTime.UtcNow.AddDays(-5) };
        var otherUser = new ActiveSession { SessionId = 5, UserId = 2, DeviceName = "Other User Device", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false, LoginAt = DateTime.UtcNow };

        await context.ActiveSessions.AddRangeAsync(active1, active2, revoked, expired, otherUser);
        await context.SaveChangesAsync();

        var handler = new GetActiveSessionsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetActiveSessionsQuery(UserId: 1, CurrentSessionId: 2), CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Select(s => s.SessionId).Should().Contain(new[] { 1, 2 });
        
        var currentSession = result.First(s => s.SessionId == 2);
        currentSession.IsCurrentSession.Should().BeTrue();

        var otherSession = result.First(s => s.SessionId == 1);
        otherSession.IsCurrentSession.Should().BeFalse();
    }

    [Fact]
    public async Task RevokeSession_OwnSession_ShouldRevokeSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session = new ActiveSession
        {
            SessionId = 15,
            UserId = 8,
            SessionToken = "sess-8",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsRevoked = false
        };
        await context.ActiveSessions.AddAsync(session);
        await context.SaveChangesAsync();

        var handler = new RevokeSessionCommandHandler(context);

        // Act
        var result = await handler.Handle(new RevokeSessionCommand(SessionId: 15, CurrentUserId: 8, IsAdmin: false), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        var updatedSession = await context.ActiveSessions.FindAsync(15);
        updatedSession!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task RevokeSession_OtherUserSession_AsNonAdmin_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session = new ActiveSession
        {
            SessionId = 25,
            UserId = 99,
            SessionToken = "sess-99",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsRevoked = false
        };
        await context.ActiveSessions.AddAsync(session);
        await context.SaveChangesAsync();

        var handler = new RevokeSessionCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new RevokeSessionCommand(SessionId: 25, CurrentUserId: 8, IsAdmin: false), CancellationToken.None));
    }

    [Fact]
    public async Task RevokeSession_OtherUserSession_AsAdmin_ShouldRevokeSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session = new ActiveSession
        {
            SessionId = 30,
            UserId = 99,
            SessionToken = "sess-99",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsRevoked = false
        };
        await context.ActiveSessions.AddAsync(session);
        await context.SaveChangesAsync();

        var handler = new RevokeSessionCommandHandler(context);

        // Act
        var result = await handler.Handle(new RevokeSessionCommand(SessionId: 30, CurrentUserId: 1, IsAdmin: true), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        var updatedSession = await context.ActiveSessions.FindAsync(30);
        updatedSession!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task RevokeSession_SessionNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new RevokeSessionCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new RevokeSessionCommand(SessionId: 9999, CurrentUserId: 1), CancellationToken.None));
    }

    #endregion

    #region Domain / Sub-domain Segregation & Multi-Role Tests

    [Fact]
    public async Task LoginWithCredentials_StudentOnAdminPortal_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var studentRole = new Role { RoleId = 1, RoleName = "Student" };
        var user = new User
        {
            UserId = 101,
            Email = "student@fpt.edu.vn",
            PasswordHash = "hash123",
            RoleId = 1,
            Role = studentRole,
            Status = "Active"
        };
        await context.Roles.AddAsync(studentRole);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("Pass123!", "hash123")).Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "student@fpt.edu.vn",
            Password = "Pass123!",
            Portal = "admin" // Trying to log in via Admin portal
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None));

        ex.Message.Should().Contain("restricted to Staff and Administrative personnel");
    }

    [Fact]
    public async Task LoginWithCredentials_StaffOnAdminPortal_ShouldLoginSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var staffRole = new Role { RoleId = 2, RoleName = "Staff" };
        var user = new User
        {
            UserId = 102,
            Email = "staff@fpt.edu.vn",
            PasswordHash = "hash123",
            RoleId = 2,
            Role = staffRole,
            Status = "Active"
        };
        await context.Roles.AddAsync(staffRole);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("Pass123!", "hash123")).Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "staff@fpt.edu.vn",
            Password = "Pass123!",
            Portal = "admin.fhub.edu.vn"
        };

        // Act
        var result = await handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.Role.Should().Be("Staff");
        result.User.Roles.Should().Contain("Staff");
    }

    [Fact]
    public async Task LoginWithCredentials_AdminOnAdminPortal_ShouldLoginSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var adminRole = new Role { RoleId = 3, RoleName = "Admin" };
        var user = new User
        {
            UserId = 103,
            Email = "admin@fpt.edu.vn",
            PasswordHash = "hash123",
            RoleId = 3,
            Role = adminRole,
            Status = "Active"
        };
        await context.Roles.AddAsync(adminRole);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("Pass123!", "hash123")).Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "admin@fpt.edu.vn",
            Password = "Pass123!",
            Portal = "admin"
        };

        // Act
        var result = await handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task LoginWithCredentials_StudentOnMainPortal_ShouldLoginSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var studentRole = new Role { RoleId = 1, RoleName = "Student" };
        var user = new User
        {
            UserId = 104,
            Email = "student@fpt.edu.vn",
            PasswordHash = "hash123",
            RoleId = 1,
            Role = studentRole,
            Status = "Active"
        };
        await context.Roles.AddAsync(studentRole);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("Pass123!", "hash123")).Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "student@fpt.edu.vn",
            Password = "Pass123!",
            Portal = "main"
        };

        // Act
        var result = await handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.Role.Should().Be("Student");
    }

    [Fact]
    public async Task LoginWithGoogle_StudentOnAdminPortal_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var studentRole = new Role { RoleId = 1, RoleName = "Student" };
        var user = new User
        {
            UserId = 105,
            Email = "student.g@fpt.edu.vn",
            GoogleId = "google-student-id",
            RoleId = 1,
            Role = studentRole,
            Status = "Active"
        };
        await context.Roles.AddAsync(studentRole);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        _googleAuthMock.Setup(g => g.ValidateIdTokenAsync("token-student"))
            .ReturnsAsync(new GoogleUserInfo { GoogleId = "google-student-id", Email = "student.g@fpt.edu.vn", FullName = "Student G", EmailVerified = true });

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithGoogleCommandHandler(context, _googleAuthMock.Object, authTokenService);

        var request = new GoogleLoginRequest
        {
            IdToken = "token-student",
            Portal = "admin"
        };

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new LoginWithGoogleCommand(request), CancellationToken.None));
    }

    [Fact]
    public async Task LoginWithCredentials_MultiRoleAndAllRoles_ShouldAggregateRolesAndPolicies()
    {
        // Arrange: User with Primary Role = Lecturer, Secondary Role = ClubLeader, Inline Policy = policy:manage-labs
        using var context = TestDbContextFactory.Create();
        var lecturerRole = new Role { RoleId = 10, RoleName = "Lecturer" };
        var clubLeaderRole = new Role { RoleId = 11, RoleName = "ClubLeader" };
        var policy1 = new Policy { PolicyId = 1, PolicyName = "policy:grade-assignments" };
        var policy2 = new Policy { PolicyId = 2, PolicyName = "policy:create-events" };
        var policy3 = new Policy { PolicyId = 3, PolicyName = "policy:manage-labs" };

        var rolePolicy1 = new RolePolicy { RoleId = 10, PolicyId = 1, Policy = policy1 };
        var rolePolicy2 = new RolePolicy { RoleId = 11, PolicyId = 2, Policy = policy2 };

        var user = new User
        {
            UserId = 200,
            Email = "lecturer.leader@fpt.edu.vn",
            PasswordHash = "hash123",
            RoleId = 10,
            Role = lecturerRole,
            Status = "Active"
        };
        var userRole = new UserRole { UserId = 200, RoleId = 11, Role = clubLeaderRole };
        var userPolicy = new UserPolicy { UserId = 200, PolicyId = 3, Policy = policy3 };

        await context.Roles.AddRangeAsync(lecturerRole, clubLeaderRole);
        await context.Policies.AddRangeAsync(policy1, policy2, policy3);
        await context.RolePolicies.AddRangeAsync(rolePolicy1, rolePolicy2);
        await context.Users.AddAsync(user);
        await context.UserRoles.AddAsync(userRole);
        await context.UserPolicies.AddAsync(userPolicy);
        await context.SaveChangesAsync();

        _passwordHasherMock.Setup(p => p.VerifyPassword("Pass123!", "hash123")).Returns(true);

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithCredentialsCommandHandler(context, _passwordHasherMock.Object, authTokenService);

        var request = new LoginRequest
        {
            Email = "lecturer.leader@fpt.edu.vn",
            Password = "Pass123!",
            Portal = "main"
        };

        // Act
        var result = await handler.Handle(new LoginWithCredentialsCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.Role.Should().Be("Lecturer");
        result.User.Roles.Should().Contain(new[] { "Lecturer", "ClubLeader" });
        result.User.Permissions.Should().Contain(new[] { "policy:grade-assignments", "policy:create-events", "policy:manage-labs" });
    }

    [Fact]
    public async Task ForgotPassword_ExistingActiveUnusedTokens_ShouldInvalidateOldTokens()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { UserId = 300, Email = "active.token.user@fpt.edu.vn", FullName = "Active Token User", Status = "Active" };
        var oldToken1 = new PasswordResetToken { PasswordResetTokenId = 10, UserId = 300, Token = "old-tok-1", CreatedAt = DateTime.UtcNow.AddMinutes(-5), ExpiresAt = DateTime.UtcNow.AddMinutes(10), IsUsed = false };
        var oldToken2 = new PasswordResetToken { PasswordResetTokenId = 11, UserId = 300, Token = "old-tok-2", CreatedAt = DateTime.UtcNow.AddMinutes(-2), ExpiresAt = DateTime.UtcNow.AddMinutes(13), IsUsed = false };
        await context.Users.AddAsync(user);
        await context.PasswordResetTokens.AddRangeAsync(oldToken1, oldToken2);
        await context.SaveChangesAsync();

        var handler = new ForgotPasswordCommandHandler(context, _jwtGeneratorMock.Object);

        // Act
        var result = await handler.Handle(new ForgotPasswordCommand(new ForgotPasswordRequest { Email = "active.token.user@fpt.edu.vn" }), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ResetToken.Should().Be("test-reset-token-67890");

        var updatedOld1 = await context.PasswordResetTokens.FindAsync(10);
        var updatedOld2 = await context.PasswordResetTokens.FindAsync(11);
        updatedOld1!.IsUsed.Should().BeTrue();
        updatedOld2!.IsUsed.Should().BeTrue();
    }

    [Fact]
    public async Task LogoutSession_WithSessionToken_ShouldRevokeMatchingSession()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session = new ActiveSession { SessionId = 50, UserId = 400, SessionToken = "token-matching-session", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        var otherSession = new ActiveSession { SessionId = 51, UserId = 400, SessionToken = "other-token", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        await context.ActiveSessions.AddRangeAsync(session, otherSession);
        await context.SaveChangesAsync();

        var handler = new LogoutSessionCommandHandler(context);

        // Act
        var result = await handler.Handle(new LogoutSessionCommand(UserId: 400, SessionId: null, SessionToken: "token-matching-session"), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var s1 = await context.ActiveSessions.FindAsync(50);
        var s2 = await context.ActiveSessions.FindAsync(51);
        s1!.IsRevoked.Should().BeTrue();
        s2!.IsRevoked.Should().BeFalse();
    }

    [Fact]
    public async Task LogoutSession_WithoutSessionIdOrToken_ShouldRevokeAllUserSessions()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var session1 = new ActiveSession { SessionId = 60, UserId = 450, SessionToken = "s60", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        var session2 = new ActiveSession { SessionId = 61, UserId = 450, SessionToken = "s61", ExpiresAt = DateTime.UtcNow.AddDays(1), IsRevoked = false };
        await context.ActiveSessions.AddRangeAsync(session1, session2);
        await context.SaveChangesAsync();

        var handler = new LogoutSessionCommandHandler(context);

        // Act
        var result = await handler.Handle(new LogoutSessionCommand(UserId: 450, SessionId: null, SessionToken: null), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var s1 = await context.ActiveSessions.FindAsync(60);
        var s2 = await context.ActiveSessions.FindAsync(61);
        s1!.IsRevoked.Should().BeTrue();
        s2!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task ResetPassword_UserNotFoundForToken_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var tokenRecord = new PasswordResetToken
        {
            PasswordResetTokenId = 99,
            UserId = 9999, // User does not exist in Users table
            Token = "orphaned-token",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        };
        await context.PasswordResetTokens.AddAsync(tokenRecord);
        await context.SaveChangesAsync();

        var handler = new ResetPasswordCommandHandler(context, _passwordHasherMock.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new ResetPasswordCommand(new ResetPasswordRequest { Token = "orphaned-token", NewPassword = "NewPassword123!", ConfirmPassword = "NewPassword123!" }), CancellationToken.None));
    }

    [Fact]
    public async Task LoginWithGoogle_NewUserWithoutName_ShouldFallbackToEmailPrefix()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleId = 1, RoleName = "Student" };
        await context.Roles.AddAsync(role);
        await context.SaveChangesAsync();

        _googleAuthMock.Setup(g => g.ValidateIdTokenAsync("google-noname-token"))
            .ReturnsAsync(new GoogleUserInfo
            {
                GoogleId = "google-noname-123",
                Email = "noname.student@fpt.edu.vn",
                FullName = "", // empty full name from Google
                EmailVerified = true
            });

        var authTokenService = new AuthTokenService(context, _jwtGeneratorMock.Object);
        var handler = new LoginWithGoogleCommandHandler(context, _googleAuthMock.Object, authTokenService);

        // Act
        var result = await handler.Handle(new LoginWithGoogleCommand(new GoogleLoginRequest { IdToken = "google-noname-token" }), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.User.FullName.Should().Be("noname.student");
    }

    #endregion
}
