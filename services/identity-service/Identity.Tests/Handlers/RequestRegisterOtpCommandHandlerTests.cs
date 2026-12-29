using Moq;
using Xunit;
using Identity.Application.Features.Commands.Auth.RequestRegisterOtp;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class RequestRegisterOtpCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<ITwoFactorService> _twoFactorMock;
    private readonly Mock<IRegistrationOtpService> _otpServiceMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly RequestRegisterOtpCommandHandler _handler;

    public RequestRegisterOtpCommandHandlerTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _twoFactorMock = new Mock<ITwoFactorService>();
        _otpServiceMock = new Mock<IRegistrationOtpService>();
        _emailServiceMock = new Mock<IEmailService>();

        _twoFactorMock.Setup(t => t.GeneratePasswordResetOtp())
            .Returns(("123456", "hash_123456"));

        _handler = new RequestRegisterOtpCommandHandler(
            _userRepoMock.Object,
            _twoFactorMock.Object,
            _otpServiceMock.Object,
            _emailServiceMock.Object
        );
    }

    [Fact]
    public async Task Handle_ValidNewEmail_GeneratesOtpStoresAndSendsEmail()
    {
        // Arrange
        var command = new RequestRegisterOtpCommand("newstudent@fpt.edu.vn");
        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("newstudent@fpt.edu.vn", result.Email);
        var isDev = string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);
        Assert.Equal(isDev ? "123456" : null, result.DevOtp);
        _otpServiceMock.Verify(o => o.StoreOtp("NEWSTUDENT@FPT.EDU.VN", "123456", "hash_123456", It.IsAny<TimeSpan?>()), Times.Once);
        _emailServiceMock.Verify(e => e.SendRegistrationOtpEmailAsync("newstudent@fpt.edu.vn", "123456", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidNewEmail_InDevelopment_ReturnsDevOtp()
    {
        var previousEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        try
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
            var command = new RequestRegisterOtpCommand("devstudent@fpt.edu.vn");
            _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            var result = await _handler.Handle(command, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal("123456", result.DevOtp);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previousEnv);
        }
    }

    [Fact]
    public async Task Handle_ExistingEmailWithPassword_ThrowsConflictException()
    {
        // Arrange
        var command = new RequestRegisterOtpCommand("existing@fpt.edu.vn");
        var existing = new User { Email = "existing@fpt.edu.vn", PasswordHash = "some_hash" };
        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("EXISTING@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_InvalidNonFptEmail_ThrowsValidationException()
    {
        // Arrange - Invalid email format is rejected
        var command = new RequestRegisterOtpCommand("not-a-valid-email");

        // Act & Assert
        await Assert.ThrowsAsync<IdentityValidationException>(() => _handler.Handle(command, CancellationToken.None));
    }
}
