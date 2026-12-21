using Moq;
using Xunit;
using Identity.Application.DTOs.Auth;
using Identity.Application.Features.Commands.Auth.RegisterUser;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Tests.Handlers;

public class RegisterUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IUserSessionRepository> _sessionRepoMock;
    private readonly Mock<IUserDeviceRepository> _deviceRepoMock;
    private readonly Mock<IPasswordHasher> _hasherMock;
    private readonly Mock<IJwtTokenGenerator> _jwtMock;
    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserCommandHandlerTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _sessionRepoMock = new Mock<IUserSessionRepository>();
        _deviceRepoMock = new Mock<IUserDeviceRepository>();
        _hasherMock = new Mock<IPasswordHasher>();
        _jwtMock = new Mock<IJwtTokenGenerator>();

        _jwtMock.Setup(j => j.AccessTokenExpirationSeconds).Returns(3600);
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns(("refresh_token_abc", "hash_abc"));
        _jwtMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>(), It.IsAny<IEnumerable<string>>(), It.IsAny<long>()))
            .Returns("jwt_access_token_xyz");

        _hasherMock.Setup(h => h.HashPassword(It.IsAny<string>()))
            .Returns("hashed_pwd_123");

        _handler = new RegisterUserCommandHandler(
            _userRepoMock.Object,
            _sessionRepoMock.Object,
            _deviceRepoMock.Object,
            _hasherMock.Object,
            _jwtMock.Object
        );
    }

    [Fact]
    public async Task Handle_ValidRequest_RegistersUserAndReturnsTokens()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "new.student@fpt.edu.vn",
            Password: "Password@123",
            FullName: "Nguyen Van A",
            StudentCode: "SE172481",
            Campus: "HL"
        );

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("jwt_access_token_xyz", result.AccessToken);
        Assert.Equal("refresh_token_abc", result.RefreshToken);
        Assert.NotNull(result.User);
        Assert.Equal("new.student@fpt.edu.vn", result.User.Email);
        Assert.Equal("SE172481", result.User.StudentCode);

        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.AssignRoleAsync(It.IsAny<long>(), RoleConstants.Student, It.IsAny<CancellationToken>()), Times.Once);
        _sessionRepoMock.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidK19Gmail_RegistersUserSuccessfully()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "TanLT.CE190370@gmail.com",
            Password: "Password@123",
            FullName: "Le Thanh Tan"
        );

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.User);
        Assert.Equal("TanLT.CE190370@gmail.com", result.User.Email);
        Assert.Equal("CE190370", result.User.StudentCode);

        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_InvalidNonFptEmail_ThrowsValidationException()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "random.user@gmail.com",
            Password: "Password@123",
            FullName: "Random User"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<IdentityValidationException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.True(ex.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Handle_K18OnGmail_ThrowsValidationException()
    {
        // Arrange - K18 cannot use gmail format, must use @fpt.edu.vn
        var command = new RegisterUserCommand(
            Email: "TanLT.CE180370@gmail.com",
            Password: "Password@123",
            FullName: "Le Thanh Tan"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<IdentityValidationException>(() => _handler.Handle(command, CancellationToken.None));
        Assert.True(ex.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Handle_DuplicateEmail_ThrowsConflictException()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "existing@fpt.edu.vn",
            Password: "Password@123",
            FullName: "Existing User"
        );

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("EXISTING@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { UserId = 1, Email = "existing@fpt.edu.vn", PasswordHash = "existing_pwd_hash" });

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShortPassword_ThrowsValidationException()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "test@fpt.edu.vn",
            Password: "123",
            FullName: "Test User"
        );

        // Act & Assert
        await Assert.ThrowsAsync<IdentityValidationException>(() => _handler.Handle(command, CancellationToken.None));
    }
    [Fact]
    public async Task Handle_ExistingGoogleUserWithoutPassword_SetsPasswordAndLogsIn()
    {
        // Arrange
        var command = new RegisterUserCommand(
            Email: "google.user@fpt.edu.vn",
            Password: "Password@123",
            FullName: "Google User",
            StudentCode: "SE172481"
        );

        var existingUser = new User
        {
            UserId = 99,
            Email = "google.user@fpt.edu.vn",
            NormalizedEmail = "GOOGLE.USER@FPT.EDU.VN",
            PasswordHash = "",
            StudentCode = "",
            AccountStatus = AccountStatusConstants.Active
        };

        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("GOOGLE.USER@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("hashed_pwd_123", existingUser.PasswordHash);
        Assert.Equal("SE172481", existingUser.StudentCode);
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _sessionRepoMock.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
