using Moq;
using Identity.Application.Features.Commands.ProcessGoogleSsoLogin;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class ProcessGoogleSsoLoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IUserDeviceRepository> _deviceRepoMock = new();
    private readonly Mock<IExternalLoginRepository> _externalRepoMock = new();
    private readonly Mock<ILoginAttemptRepository> _attemptRepoMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly Mock<IGoogleTokenValidator> _googleValidatorMock = new();

    private readonly ProcessGoogleSsoLoginCommandHandler _handler;

    public ProcessGoogleSsoLoginCommandHandlerTests()
    {
        _handler = new ProcessGoogleSsoLoginCommandHandler(
            _userRepoMock.Object,
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _externalRepoMock.Object,
            _attemptRepoMock.Object,
            _jwtMock.Object,
            _googleValidatorMock.Object
        );
    }

    [Fact]
    public async Task Handle_ExistingExternalLogin_LogsInSuccessfully()
    {
        var googleInfo = new GoogleUserInfo
        {
            Subject = "google-sub-123",
            Email = "student@fpt.edu.vn",
            EmailVerified = true,
            Name = "FPT Student"
        };

        var externalLogin = new ExternalLogin
        {
            ExternalLoginId = 1,
            UserId = 20,
            Provider = "GOOGLE",
            ProviderUserId = "google-sub-123"
        };

        var user = new User
        {
            UserId = 20,
            Email = "student@fpt.edu.vn",
            AccountStatus = AccountStatusConstants.Active
        };

        _googleValidatorMock.Setup(g => g.ValidateAsync("valid-id-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(googleInfo);
        _externalRepoMock.Setup(e => e.GetByProviderAndProviderUserIdAsync("GOOGLE", "google-sub-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(externalLogin);
        _userRepoMock.Setup(u => u.GetByIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepoMock.Setup(u => u.GetRolesByUserIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt-token");

        var command = new ProcessGoogleSsoLoginCommand("valid-id-token");

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("jwt-token", result.AccessToken);
        Assert.Equal(20, result.User?.UserId);
        _sessionRepoMock.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NewUser_AutoProvisionsStudentUser_AndLinksGoogle()
    {
        var googleInfo = new GoogleUserInfo
        {
            Subject = "google-sub-new",
            Email = "he163421@fpt.edu.vn",
            EmailVerified = true,
            Name = "New FPT Student"
        };

        _googleValidatorMock.Setup(g => g.ValidateAsync("valid-id-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(googleInfo);
        _externalRepoMock.Setup(e => e.GetByProviderAndProviderUserIdAsync("GOOGLE", "google-sub-new", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalLogin?)null);
        _userRepoMock.Setup(u => u.GetByNormalizedEmailAsync("HE163421@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns(("refresh-plain", "refresh-hash"));
        _jwtMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>(), It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt-token");
        _userRepoMock.Setup(u => u.GetRolesByUserIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        var command = new ProcessGoogleSsoLoginCommand("valid-id-token");

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        // Verify User was created with Student role and StudentCode extracted
        _userRepoMock.Verify(u => u.AddAsync(It.Is<User>(usr => usr.StudentCode == "HE163421" && usr.Email == "he163421@fpt.edu.vn"), It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(u => u.AssignRoleAsync(It.IsAny<long>(), RoleConstants.Student, It.IsAny<CancellationToken>()), Times.Once);
        _externalRepoMock.Verify(e => e.AddAsync(It.Is<ExternalLogin>(el => el.Provider == "GOOGLE"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UnverifiedGoogleEmail_ThrowsUnauthorizedException()
    {
        var googleInfo = new GoogleUserInfo
        {
            Subject = "sub",
            Email = "unverified@gmail.com",
            EmailVerified = false
        };

        _googleValidatorMock.Setup(g => g.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(googleInfo);

        var command = new ProcessGoogleSsoLoginCommand("token");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Contains("not verified", ex.Message);
    }

    [Fact]
    public async Task Handle_NonFptGoogleEmail_ThrowsUnauthorizedException()
    {
        var googleInfo = new GoogleUserInfo
        {
            Subject = "sub-gmail",
            Email = "student.k19@gmail.com",
            EmailVerified = true
        };

        _googleValidatorMock.Setup(g => g.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(googleInfo);

        var command = new ProcessGoogleSsoLoginCommand("token");

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.Contains("@fpt.edu.vn", ex.Message);
    }
}
