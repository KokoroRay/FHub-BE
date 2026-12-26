using Moq;
using Identity.Application.Behaviors;
using Identity.Application.DTOs.Auth;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.Users.CreateUser;
using Identity.Application.Features.Commands.Auth.ProcessRefreshToken;
using Identity.Application.Features.Queries.Users.GetUserById;
using Identity.Application.Features.Queries.Users.GetUsersList;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using Xunit;

namespace Identity.Tests.Handlers;

public class UserQueryAndCommandTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUserSessionRepository> _sessionRepoMock = new();
    private readonly Mock<IStaffRepository> _staffRepoMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();

    #region GetUserByIdQueryHandler

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetUserById_InvalidId_ThrowsIdentityValidationException(long id)
    {
        var handler = new GetUserByIdQueryHandler(_userRepoMock.Object);
        var query = new GetUserByIdQuery(id);

        await Assert.ThrowsAsync<IdentityValidationException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserById_NotFound_ThrowsNotFoundException()
    {
        _userRepoMock.Setup(r => r.GetUserDetailAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDetailDto?)null);

        var handler = new GetUserByIdQueryHandler(_userRepoMock.Object);
        var query = new GetUserByIdQuery(99);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserById_Found_ReturnsDto()
    {
        var dto = new UserDetailDto { UserId = 1, Email = "test@fpt.edu.vn" };
        _userRepoMock.Setup(r => r.GetUserDetailAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var handler = new GetUserByIdQueryHandler(_userRepoMock.Object);
        var query = new GetUserByIdQuery(1);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.UserId);
        Assert.Equal("test@fpt.edu.vn", result.Email);
    }

    #endregion

    #region GetUsersListQueryHandler

    [Fact]
    public async Task GetUsersList_ClampsPaginationAndReturnsPagedResult()
    {
        var users = new List<UserSummaryDto>
        {
            new() { UserId = 1, Email = "u1@fpt.edu.vn" },
            new() { UserId = 2, Email = "u2@fpt.edu.vn" }
        };

        _userRepoMock.Setup(r => r.GetUsersPagedAsync(
            "test", "STUDENT", "HL", "ACTIVE", true, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((users, 2));

        var handler = new GetUsersListQueryHandler(_userRepoMock.Object);
        var query = new GetUsersListQuery("test", "STUDENT", "HL", "ACTIVE", true, PageNumber: -1, PageSize: 500);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(100, result.PageSize);
        Assert.Equal(2, result.Items.Count);
    }

    #endregion

    #region CreateUserCommandHandler

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateUser_EmptyEmail_ThrowsIdentityValidationException(string email)
    {
        var handler = new CreateUserCommandHandler(_userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateUserCommand(email);

        await Assert.ThrowsAsync<IdentityValidationException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateUser_EmailExists_ThrowsConflictException()
    {
        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("TEST@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { UserId = 5 });

        var handler = new CreateUserCommandHandler(_userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateUserCommand("test@fpt.edu.vn");

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateUser_ValidCommand_CreatesUserAndReturnsResult()
    {
        _userRepoMock.Setup(r => r.GetByNormalizedEmailAsync("NEW@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _passwordHasherMock.Setup(p => p.HashPassword(It.IsAny<string>()))
            .Returns("hashed_pwd");

        var handler = new CreateUserCommandHandler(_userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateUserCommand(
            Email: "new@fpt.edu.vn",
            FullName: "New Student",
            StudentId: "SE12345",
            Role: "Student",
            Password: "SecurePassword123!");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("new@fpt.edu.vn", result.Email);
        Assert.Equal("SE12345", result.StudentCode);
        Assert.Equal(RoleConstants.Student, result.Role);

        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.AssignRoleAsync(It.IsAny<long>(), RoleConstants.Student, It.IsAny<CancellationToken>()), Times.Once);
        _userRepoMock.Verify(r => r.EnsureProfileAsync(It.IsAny<long>(), "New Student", It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ProcessRefreshTokenCommandHandler

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ProcessRefreshToken_EmptyToken_ThrowsIdentityValidationException(string token)
    {
        var handler = new ProcessRefreshTokenCommandHandler(
            _sessionRepoMock.Object, _userRepoMock.Object, _staffRepoMock.Object, _jwtMock.Object);

        var command = new ProcessRefreshTokenCommand(token);

        await Assert.ThrowsAsync<IdentityValidationException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessRefreshToken_SessionNullOrRevoked_ThrowsUnauthorizedException()
    {
        _jwtMock.Setup(j => j.HashToken("valid_raw_token")).Returns("hashed_token");
        _sessionRepoMock.Setup(s => s.GetByRefreshTokenHashAsync("hashed_token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountSession { SessionId = 1, RevokedAt = DateTime.UtcNow });

        var handler = new ProcessRefreshTokenCommandHandler(
            _sessionRepoMock.Object, _userRepoMock.Object, _staffRepoMock.Object, _jwtMock.Object);

        var command = new ProcessRefreshTokenCommand("valid_raw_token");

        await Assert.ThrowsAsync<UnauthorizedException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessRefreshToken_TokenExpired_ThrowsUnauthorizedException()
    {
        _jwtMock.Setup(j => j.HashToken("expired_raw_token")).Returns("hashed_token");
        _sessionRepoMock.Setup(s => s.GetByRefreshTokenHashAsync("hashed_token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountSession
            {
                SessionId = 1,
                RevokedAt = null,
                RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(-5)
            });

        var handler = new ProcessRefreshTokenCommandHandler(
            _sessionRepoMock.Object, _userRepoMock.Object, _staffRepoMock.Object, _jwtMock.Object);

        var command = new ProcessRefreshTokenCommand("expired_raw_token");

        await Assert.ThrowsAsync<UnauthorizedException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessRefreshToken_ValidUserSession_RefreshesAndReturnsDto()
    {
        _jwtMock.Setup(j => j.HashToken("active_raw_token")).Returns("hashed_token");
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns(("new_raw_refresh", "new_hashed_refresh"));

        var session = new AccountSession
        {
            SessionId = 10,
            UserId = 5,
            StaffId = null,
            RevokedAt = null,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _sessionRepoMock.Setup(s => s.GetByRefreshTokenHashAsync("hashed_token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        var user = new User { UserId = 5, Email = "user@fpt.edu.vn", AccountStatus = AccountStatusConstants.Active };
        _userRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepoMock.Setup(r => r.GetRolesByUserIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { RoleConstants.Student });

        _jwtMock.Setup(j => j.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), session.SessionId))
            .Returns("new_access_token");

        var handler = new ProcessRefreshTokenCommandHandler(
            _sessionRepoMock.Object, _userRepoMock.Object, _staffRepoMock.Object, _jwtMock.Object);

        var command = new ProcessRefreshTokenCommand("active_raw_token", "127.0.0.1", "Mozilla");

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("new_access_token", response.AccessToken);
        Assert.Equal("new_raw_refresh", response.RefreshToken);
        Assert.Equal("user@fpt.edu.vn", response.User!.Email);
        _sessionRepoMock.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ValidationBehavior Tests

    [Fact]
    public async Task ValidationBehavior_ValidRequest_ProceedsNext()
    {
        var validatorMock = new Mock<IValidator<GetUserByIdQuery>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<GetUserByIdQuery>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var behavior = new ValidationBehavior<GetUserByIdQuery, UserDetailDto>(new[] { validatorMock.Object });
        var expectedDto = new UserDetailDto { UserId = 1 };

        var result = await behavior.Handle(
            new GetUserByIdQuery(1),
            (ct) => Task.FromResult(expectedDto),
            CancellationToken.None);

        Assert.Equal(1, result.UserId);
    }

    [Fact]
    public async Task ValidationBehavior_InvalidRequest_ThrowsIdentityValidationException()
    {
        var validatorMock = new Mock<IValidator<GetUserByIdQuery>>();
        var failures = new List<ValidationFailure> { new("UserId", "UserId must be positive") };
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<GetUserByIdQuery>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(failures));

        var behavior = new ValidationBehavior<GetUserByIdQuery, UserDetailDto>(new[] { validatorMock.Object });

        await Assert.ThrowsAsync<IdentityValidationException>(() =>
            behavior.Handle(new GetUserByIdQuery(0), (ct) => Task.FromResult(new UserDetailDto()), CancellationToken.None));
    }

    #endregion

    #region IdentityExceptions & DTOs Tests

    [Fact]
    public void IdentityExceptions_Constructors_ShouldWorkProperly()
    {
        var inner = new Exception("Inner exception");
        var exWithInner = new IdentityException("Message", inner);
        Assert.Equal("Message", exWithInner.Message);
        Assert.Equal(inner, exWithInner.InnerException);

        var notFound = new NotFoundException("User not found message");
        Assert.Equal("User not found message", notFound.Message);

        var forbidden = new ForbiddenException("Forbidden access");
        Assert.Equal("Forbidden access", forbidden.Message);

        var lockDate = DateTime.UtcNow.AddMinutes(30);
        var locked = new AccountLockedException(lockDate, "Account locked");
        Assert.Equal(lockDate, locked.LockedUntil);
        Assert.Equal("Account locked", locked.Message);

        var dict = new Dictionary<string, string[]> { { "Email", new[] { "Invalid format" } } };
        var validationDict = new IdentityValidationException(dict);
        Assert.True(validationDict.Errors.ContainsKey("Email"));
    }

    [Fact]
    public void ApiResponse_GenericsAndNonGenerics_Methods_ShouldSetProperties()
    {
        var okGeneric = ApiResponse<string>.Ok("data", "Success");
        Assert.True(okGeneric.Success);
        Assert.Equal("data", okGeneric.Data);
        Assert.Equal("Success", okGeneric.Message);

        var createdGeneric = ApiResponse<int>.Created(100, "Created");
        Assert.True(createdGeneric.Success);
        Assert.Equal(100, createdGeneric.Data);

        var failGeneric = ApiResponse<string>.Fail("Failed", "fallbackData");
        Assert.False(failGeneric.Success);
        Assert.Equal("fallbackData", failGeneric.Data);

        var okNonGeneric = ApiResponse.Ok("Success non-generic");
        Assert.True(okNonGeneric.Success);

        var failNonGeneric = ApiResponse.Fail("Fail non-generic");
        Assert.False(failNonGeneric.Success);

        var paged = PagedResult<string>.Create(new[] { "item" }, totalCount: 1, pageNumber: 1, pageSize: 10);
        Assert.Equal(1, paged.TotalPages);
        Assert.False(paged.HasPreviousPage);
        Assert.False(paged.HasNextPage);
    }

    #endregion
}
