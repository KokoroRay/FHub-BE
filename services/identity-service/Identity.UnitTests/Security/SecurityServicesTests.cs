using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.Infrastructure.Security;

namespace Identity.UnitTests.Security;

public class SecurityServicesTests
{
    [Fact]
    public void PasswordHasher_HashAndVerify_ShouldWorkCorrectly()
    {
        var hasher = new PasswordHasher();
        var rawPassword = "StrongPassword@2026";

        var hash = hasher.HashPassword(rawPassword);

        hash.Should().NotBeNullOrWhiteSpace();
        hash.Should().NotBe(rawPassword);

        var verifySuccess = hasher.VerifyPassword(rawPassword, hash);
        verifySuccess.Should().BeTrue();

        var verifyFail = hasher.VerifyPassword("WrongPassword123", hash);
        verifyFail.Should().BeFalse();
    }

    [Fact]
    public void JwtTokenGenerator_GenerateAccessToken_ShouldIncludeAllClaims()
    {
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["JwtSettings:Secret"])
            .Returns("ThisIsASecretKeyForTestingJwtTokenGeneration2026!");
        configMock.Setup(c => c["JwtSettings:Issuer"]).Returns("FHub.TestIssuer");
        configMock.Setup(c => c["JwtSettings:Audience"]).Returns("FHub.TestAudience");
        configMock.Setup(c => c["JwtSettings:AccessTokenExpirationMinutes"]).Returns("60");
        configMock.Setup(c => c["JwtSettings:RefreshTokenExpirationDays"]).Returns("7");

        var jwtGen = new JwtTokenGenerator(configMock.Object);

        var user = new User
        {
            UserId = 42,
            Email = "tester@fpt.edu.vn",
            FullName = "Tester User",
            Status = "Active"
        };

        var roles = new List<string> { "Student", "ClubLeader" };
        var permissions = new List<string> { "policy:view-events", "policy:create-events" };

        var token = jwtGen.GenerateAccessToken(user, "session-999", roles, permissions);

        token.Should().NotBeNullOrWhiteSpace();

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        jwtToken.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value.Should().Be("42");
        jwtToken.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value.Should().Be("tester@fpt.edu.vn");
        jwtToken.Claims.First(c => c.Type == "sessionId").Value.Should().Be("session-999");
        jwtToken.Claims.Where(c => c.Type == "role").Select(c => c.Value).Should().Contain(new[] { "Student", "ClubLeader" });
        jwtToken.Claims.Where(c => c.Type == "permission").Select(c => c.Value).Should().Contain(new[] { "policy:view-events", "policy:create-events" });
    }

    [Fact]
    public void JwtTokenGenerator_GenerateRefreshTokenAndResetToken_ShouldBeValidAndUnique()
    {
        var configMock = new Mock<IConfiguration>();
        var jwtGen = new JwtTokenGenerator(configMock.Object);

        var rt1 = jwtGen.GenerateRefreshToken();
        var rt2 = jwtGen.GenerateRefreshToken();
        rt1.Should().NotBeNullOrWhiteSpace();
        rt2.Should().NotBeNullOrWhiteSpace();
        rt1.Should().NotBe(rt2);

        var reset1 = jwtGen.GenerateResetToken();
        var reset2 = jwtGen.GenerateResetToken();
        reset1.Should().NotBeNullOrWhiteSpace();
        reset2.Should().NotBeNullOrWhiteSpace();
        reset1.Length.Should().Be(64); // 32 bytes hex = 64 characters
        reset1.Should().NotBe(reset2);
    }

    [Fact]
    public async Task GoogleAuthService_MockToken_ShouldReturnValidUserInfo()
    {
        var configMock = new Mock<IConfiguration>();
        var loggerMock = new Mock<ILogger<GoogleAuthService>>();
        var service = new GoogleAuthService(configMock.Object, loggerMock.Object);

        var result = await service.ValidateIdTokenAsync("mock-google:hoangnam@fpt.edu.vn:Hoang Nam");

        result.Should().NotBeNull();
        result.Email.Should().Be("hoangnam@fpt.edu.vn");
        result.FullName.Should().Be("Hoang Nam");
        result.EmailVerified.Should().BeTrue();
    }

    [Fact]
    public async Task GoogleAuthService_EmptyToken_ShouldThrowInvalidCredentialException()
    {
        var configMock = new Mock<IConfiguration>();
        var loggerMock = new Mock<ILogger<GoogleAuthService>>();
        var service = new GoogleAuthService(configMock.Object, loggerMock.Object);

        await Assert.ThrowsAsync<InvalidCredentialException>(() => service.ValidateIdTokenAsync(""));
        await Assert.ThrowsAsync<InvalidCredentialException>(() => service.ValidateIdTokenAsync("   "));
    }

    [Fact]
    public async Task GoogleAuthService_InvalidJwt_ShouldThrowInvalidCredentialException()
    {
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["Authentication:Google:ClientId"]).Returns("some-client-id");
        var loggerMock = new Mock<ILogger<GoogleAuthService>>();
        var service = new GoogleAuthService(configMock.Object, loggerMock.Object);

        await Assert.ThrowsAsync<InvalidCredentialException>(() => service.ValidateIdTokenAsync("invalid.jwt.token.string"));
    }

    [Fact]
    public async Task GoogleAuthService_MockTokenVariations_ShouldHandleDefaultFallbacks()
    {
        var configMock = new Mock<IConfiguration>();
        var loggerMock = new Mock<ILogger<GoogleAuthService>>();
        var service = new GoogleAuthService(configMock.Object, loggerMock.Object);

        // 1. mock-google: with no email or name
        var res1 = await service.ValidateIdTokenAsync("mock-google:");
        res1.Email.Should().Be("testuser@fpt.edu.vn");
        res1.FullName.Should().Be("Test User");
        res1.EmailVerified.Should().BeTrue();

        // 2. mock-google:onlyemail@fpt.edu.vn
        var res2 = await service.ValidateIdTokenAsync("mock-google:onlyemail@fpt.edu.vn");
        res2.Email.Should().Be("onlyemail@fpt.edu.vn");
        res2.FullName.Should().Be("Test User");

        // 3. mock-google::CustomName (empty email part)
        var res3 = await service.ValidateIdTokenAsync("mock-google::CustomName");
        res3.Email.Should().Be("testuser@fpt.edu.vn");
        res3.FullName.Should().Be("CustomName");
    }

    [Fact]
    public async Task GoogleAuthService_InvalidJwtWithoutClientId_ShouldThrowInvalidCredentialException()
    {
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["Authentication:Google:ClientId"]).Returns((string?)null);
        var loggerMock = new Mock<ILogger<GoogleAuthService>>();
        var service = new GoogleAuthService(configMock.Object, loggerMock.Object);

        await Assert.ThrowsAsync<InvalidCredentialException>(() => service.ValidateIdTokenAsync("invalid.raw.token"));
    }

    [Fact]
    public async Task AuthTokenService_PortalAndRoleVariations_ShouldBehaveCorrectly()
    {
        using var context = Identity.UnitTests.Helpers.TestDbContextFactory.Create();
        var jwtGenMock = new Mock<IJwtTokenGenerator>();
        jwtGenMock.Setup(j => j.GetAccessTokenExpirationMinutes()).Returns(60);
        jwtGenMock.Setup(j => j.GetRefreshTokenExpirationDays()).Returns(7);
        jwtGenMock.Setup(j => j.GenerateRefreshToken()).Returns("rt-token");
        jwtGenMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>()))
            .Returns("access-token");

        var service = new AuthTokenService(context, jwtGenMock.Object);

        // User without roles in DB -> default role Student, default device info
        var userNoRole = new User { UserId = 500, Email = "norole@fpt.edu.vn", FullName = "No Role", Status = "Active" };
        context.Users.Add(userNoRole);
        await context.SaveChangesAsync();
        var resultNoRole = await service.IssueTokensAndRecordSessionAsync(userNoRole, null, null, null, portal: null);
        resultNoRole.User.Role.Should().Be("Student");

        // Test staff/admin portal variations with admin-type roles
        var adminRoles = new[] { "Admin", "SuperAdmin", "Staff", "Officer", "Moderator", "Manager", "SystemAdmin", "SchoolRep" };
        var portalVariations = new[] { "admin", "staff", "admin.fhub.edu.vn", "staff.fhub.edu.vn", "app-admin-portal", "app-staff-portal" };

        int testUserId = 601;
        for (int i = 0; i < adminRoles.Length; i++)
        {
            var roleName = adminRoles[i];
            var role = new Role { RoleName = roleName };
            context.Roles.Add(role);
            await context.SaveChangesAsync();

            var u = new User { UserId = testUserId++, Email = $"{roleName.ToLower()}_{i}@fpt.edu.vn", Status = "Active" };
            context.Users.Add(u);
            await context.SaveChangesAsync();

            context.UserRoles.Add(new UserRole { UserId = u.UserId, RoleId = role.RoleId });
            await context.SaveChangesAsync();

            var portal = portalVariations[i % portalVariations.Length];

            var authRes = await service.IssueTokensAndRecordSessionAsync(u, "Device", "Type", "1.1.1.1", portal: portal);
            authRes.User.Role.Should().Be(roleName);
        }

        // Test student attempting each admin portal variation -> ForbiddenException
        var studentRole = new Role { RoleName = "Student" };
        context.Roles.Add(studentRole);
        await context.SaveChangesAsync();

        var student = new User { UserId = 999, Email = "student999@fpt.edu.vn", Status = "Active" };
        context.Users.Add(student);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = student.UserId, RoleId = studentRole.RoleId });
        await context.SaveChangesAsync();

        foreach (var portal in portalVariations)
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.IssueTokensAndRecordSessionAsync(student, "Dev", "Typ", "1.1.1.1", portal: portal));
        }
    }

    [Fact]
    public void PasswordHasher_EdgeCases_ShouldHandleGracefully()
    {
        var hasher = new PasswordHasher();

        Assert.Throws<ArgumentException>(() => hasher.HashPassword(""));
        Assert.Throws<ArgumentException>(() => hasher.HashPassword(null!));

        hasher.VerifyPassword("", "hash").Should().BeFalse();
        hasher.VerifyPassword("password", "").Should().BeFalse();
        hasher.VerifyPassword("password", "invalid-bcrypt-format").Should().BeFalse();
    }

    [Fact]
    public void JwtTokenGenerator_ExpirationGetters_ShouldReturnConfiguredValues()
    {
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["JwtSettings:AccessTokenExpirationMinutes"]).Returns("120");
        configMock.Setup(c => c["JwtSettings:RefreshTokenExpirationDays"]).Returns("14");

        var jwtGen = new JwtTokenGenerator(configMock.Object);

        jwtGen.GetAccessTokenExpirationMinutes().Should().Be(120);
        jwtGen.GetRefreshTokenExpirationDays().Should().Be(14);
    }
}
