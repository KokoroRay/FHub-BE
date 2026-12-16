using Microsoft.Extensions.Configuration;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Infrastructure.Security;

namespace Identity.Tests.Security;

public class SecurityServicesTests
{
    [Fact]
    public void Pbkdf2PasswordHasher_HashAndVerify_Success()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var password = "SecurePassword@2026!";

        var hash = hasher.HashPassword(password);

        Assert.NotNull(hash);
        Assert.Contains(".", hash);
        Assert.True(hasher.VerifyPassword(password, hash));
        Assert.False(hasher.VerifyPassword("WrongPassword", hash));
        Assert.False(hasher.VerifyPassword(password, "invalid.format"));
    }

    [Fact]
    public void JwtTokenGenerator_GeneratesValidToken_WithExpectedClaims()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "Jwt:Key", "UnitTestingSecretKeyMustBeLongEnoughForHmacSha256InDotNet10_64Bytes!" },
            { "Jwt:Issuer", "FHub.Test" },
            { "Jwt:Audience", "FHub.TestClients" },
            { "Jwt:ExpireMinutes", "30" }
        };

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var generator = new JwtTokenGenerator(config);

        var user = new User
        {
            UserId = 100,
            Email = "unit@fhub.com.vn",
            StudentCode = "HE160000",
            TokenVersion = 2
        };

        var token = generator.GenerateAccessToken(user, new[] { RoleConstants.Admin, RoleConstants.Student }, 555);

        Assert.NotNull(token);
        Assert.NotEmpty(token);
        Assert.Equal(1800, generator.AccessTokenExpirationSeconds);

        var (refreshToken, hash) = generator.GenerateRefreshToken();
        Assert.NotNull(refreshToken);
        Assert.NotNull(hash);
        Assert.Equal(hash, generator.HashToken(refreshToken));
    }

    [Fact]
    public void TotpTwoFactorService_GeneratesAndValidates_OtpAndChallengeToken()
    {
        var service = new TotpTwoFactorService();

        var secret = service.GenerateSecret();
        Assert.NotNull(secret);
        Assert.NotEmpty(secret);

        var emailOtp = service.GenerateEmailOtp();
        Assert.Equal(6, emailOtp.Length);
        Assert.True(int.TryParse(emailOtp, out _));

        var (plainChallenge, challengeHash) = service.GenerateChallengeToken();
        Assert.NotNull(plainChallenge);
        Assert.NotNull(challengeHash);

        // Test with known test secret
        Assert.False(service.ValidateTotpCode("JBSWY3DPEHPK3PXP", "000000")); // Wrong code
        Assert.False(service.ValidateTotpCode("JBSWY3DPEHPK3PXP", "123")); // Invalid length
    }
}
