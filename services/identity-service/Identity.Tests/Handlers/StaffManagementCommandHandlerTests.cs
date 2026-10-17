using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Staff;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.Staff.CreateStaff;
using Identity.Application.Features.Commands.Staff.DeleteStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaffStatus;
using Identity.Application.Features.Queries.Staff.GetStaffById;
using Identity.Application.Features.Queries.Staff.GetStaffList;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Handlers;

public class StaffManagementCommandHandlerTests
{
    private readonly Mock<IStaffRepository> _staffRepoMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;

    public StaffManagementCommandHandlerTests()
    {
        _staffRepoMock = new Mock<IStaffRepository>();
        _userRepoMock = new Mock<IUserRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();

        _passwordHasherMock
            .Setup(p => p.HashPassword(It.IsAny<string>()))
            .Returns("hashed_password_sample_123");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1. GetStaffListQueryHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetStaffList_ReturnsPagedResult()
    {
        // Arrange
        var items = new List<StaffSummaryDto>
        {
            new StaffSummaryDto { StaffId = 1, Email = "rep@fpt.edu.vn", RoleCode = RoleConstants.SchoolRepresentative, Campus = "HL" },
            new StaffSummaryDto { StaffId = 2, Email = "mod@fpt.edu.vn", RoleCode = RoleConstants.CommunityModerator, Campus = "HCM" }
        };

        _staffRepoMock
            .Setup(r => r.GetStaffPagedAsync(null, null, null, null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 2));

        var handler = new GetStaffListQueryHandler(_staffRepoMock.Object);
        var query = new GetStaffListQuery();

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("rep@fpt.edu.vn", result.Items[0].Email);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. GetStaffByIdQueryHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetStaffById_ExistingStaff_ReturnsStaffDetail()
    {
        // Arrange
        var detail = new StaffDetailDto
        {
            StaffId = 5,
            Email = "officer@fpt.edu.vn",
            FullName = "Nguyen Van Officer",
            RoleCode = RoleConstants.SchoolRepresentative,
            Department = "Phòng Quản lý Đào tạo",
            Campus = "HL",
            AccountStatus = AccountStatusConstants.Active
        };

        _staffRepoMock
            .Setup(r => r.GetStaffDetailAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        var handler = new GetStaffByIdQueryHandler(_staffRepoMock.Object);
        var query = new GetStaffByIdQuery(5);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.StaffId);
        Assert.Equal("Nguyen Van Officer", result.FullName);
        Assert.Equal(RoleConstants.SchoolRepresentative, result.RoleCode);
    }

    [Fact]
    public async Task GetStaffById_NotFound_ThrowsNotFoundException()
    {
        // Arrange
        _staffRepoMock
            .Setup(r => r.GetStaffDetailAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StaffDetailDto?)null);

        var handler = new GetStaffByIdQueryHandler(_staffRepoMock.Object);
        var query = new GetStaffByIdQuery(999);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. CreateStaffCommandHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateStaff_ValidSchoolRepresentative_CreatesSuccessfully()
    {
        // Arrange
        var role = new Role { RoleId = 10, RoleCode = RoleConstants.SchoolRepresentative, RoleName = "School Representative" };

        _staffRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("REP@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Staff?)null);

        _userRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("REP@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _staffRepoMock
            .Setup(r => r.GetRoleByCodeAsync(RoleConstants.SchoolRepresentative, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        var handler = new CreateStaffCommandHandler(_staffRepoMock.Object, _userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateStaffCommand(
            Email: "rep@fpt.edu.vn",
            FullName: "Doan Van Rep",
            Role: RoleConstants.SchoolRepresentative,
            Department: "Phòng Quản lý Đào tạo",
            Campus: "HL"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("rep@fpt.edu.vn", result.Email);
        Assert.Equal("Doan Van Rep", result.FullName);
        Assert.Equal(RoleConstants.SchoolRepresentative, result.Role);
        Assert.Equal("HL", result.Campus);

        _staffRepoMock.Verify(r => r.AddAsync(It.Is<Staff>(s => s.Email == "rep@fpt.edu.vn" && s.RoleId == 10), It.IsAny<CancellationToken>()), Times.Once);
        _staffRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _staffRepoMock.Verify(r => r.EnsureGovernanceAccountAsync(It.IsAny<long>(), RoleConstants.SchoolRepresentative, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateStaff_ValidCommunityModerator_CreatesSuccessfully()
    {
        // Arrange
        var role = new Role { RoleId = 11, RoleCode = RoleConstants.CommunityModerator, RoleName = "Community Moderator" };

        _staffRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("MOD@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Staff?)null);

        _userRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("MOD@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _staffRepoMock
            .Setup(r => r.GetRoleByCodeAsync(RoleConstants.CommunityModerator, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        var handler = new CreateStaffCommandHandler(_staffRepoMock.Object, _userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateStaffCommand(
            Email: "mod@fpt.edu.vn",
            FullName: "Pham Thi Mod",
            Role: RoleConstants.CommunityModerator,
            Department: "Ban Kiểm duyệt Nội dung",
            Campus: "HCM"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("mod@fpt.edu.vn", result.Email);
        Assert.Equal(RoleConstants.CommunityModerator, result.Role);
        Assert.Equal("Ban Kiểm duyệt Nội dung", result.Department);
    }

    [Fact]
    public async Task CreateStaff_EmailExistsInStaff_ThrowsConflictException()
    {
        // Arrange
        _staffRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("EXISTING@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Staff { StaffId = 1, Email = "existing@fpt.edu.vn" });

        var handler = new CreateStaffCommandHandler(_staffRepoMock.Object, _userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateStaffCommand("existing@fpt.edu.vn", Role: RoleConstants.SchoolRepresentative);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateStaff_EmailExistsInUsers_ThrowsConflictException()
    {
        // Arrange
        _staffRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("STUDENT@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Staff?)null);

        _userRepoMock
            .Setup(r => r.GetByNormalizedEmailAsync("STUDENT@FPT.EDU.VN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { UserId = 20, Email = "student@fpt.edu.vn" });

        var handler = new CreateStaffCommandHandler(_staffRepoMock.Object, _userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateStaffCommand("student@fpt.edu.vn", Role: RoleConstants.SchoolRepresentative);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateStaff_InvalidRoleStudent_ThrowsIdentityValidationException()
    {
        // Arrange - Reject Student role when creating Staff
        var handler = new CreateStaffCommandHandler(_staffRepoMock.Object, _userRepoMock.Object, _passwordHasherMock.Object);
        var command = new CreateStaffCommand("new@fpt.edu.vn", Role: RoleConstants.Student);

        // Act & Assert
        await Assert.ThrowsAsync<IdentityValidationException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. UpdateStaffCommandHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateStaff_ValidDetails_UpdatesSuccessfully()
    {
        // Arrange
        var staff = new Staff
        {
            StaffId = 3,
            AccountStatus = AccountStatusConstants.Active,
            RoleId = 10
        };

        var detail = new StaffDetailDto
        {
            StaffId = 3,
            FullName = "Old Name",
            Department = "Old Dept",
            Campus = "HL",
            AccountStatus = AccountStatusConstants.Active
        };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        _staffRepoMock
            .Setup(r => r.GetStaffDetailAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        var handler = new UpdateStaffCommandHandler(_staffRepoMock.Object);
        var command = new UpdateStaffCommand(
            StaffId: 3,
            FullName: "New Name",
            Department: "New Dept",
            Campus: "HCM"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("New Name", result.FullName);
        Assert.Equal("New Dept", result.Department);
        Assert.Equal("HCM", result.Campus);

        _staffRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStaff_DemoteLastAdmin_ThrowsConflictException()
    {
        // Arrange
        var adminRole = new Role { RoleId = 1, RoleCode = RoleConstants.Admin };
        var modRole = new Role { RoleId = 2, RoleCode = RoleConstants.CommunityModerator };

        var staff = new Staff
        {
            StaffId = 1,
            RoleId = 1,
            Role = adminRole,
            AccountStatus = AccountStatusConstants.Active
        };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        _staffRepoMock
            .Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Only 1 active admin!

        var handler = new UpdateStaffCommandHandler(_staffRepoMock.Object);
        var command = new UpdateStaffCommand(StaffId: 1, Role: RoleConstants.CommunityModerator);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. UpdateStaffStatusCommandHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateStaffStatus_ValidSuspend_UpdatesAndCallsRepo()
    {
        // Arrange
        var staff = new Staff { StaffId = 4, AccountStatus = AccountStatusConstants.Active };
        var updatedDetail = new StaffDetailDto { StaffId = 4, AccountStatus = AccountStatusConstants.Suspended };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        _staffRepoMock
            .Setup(r => r.GetStaffDetailAsync(4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedDetail);

        var handler = new UpdateStaffStatusCommandHandler(_staffRepoMock.Object);
        var command = new UpdateStaffStatusCommand(4, AccountStatusConstants.Suspended, "Violation of moderation policy", 1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AccountStatusConstants.Suspended, result.AccountStatus);

        _staffRepoMock.Verify(r => r.UpdateAccountStatusAsync(
            4, AccountStatusConstants.Suspended, "Violation of moderation policy", ChangeSourceConstants.AdminAction, 1, It.IsAny<CancellationToken>()), Times.Once);
        _staffRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStaffStatus_SelfSuspend_ThrowsForbiddenException()
    {
        // Arrange - Admin cannot suspend self
        var handler = new UpdateStaffStatusCommandHandler(_staffRepoMock.Object);
        var command = new UpdateStaffStatusCommand(1, AccountStatusConstants.Suspended, "Mistake", 1);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateStaffStatus_SuspendLastAdmin_ThrowsConflictException()
    {
        // Arrange
        var adminRole = new Role { RoleId = 1, RoleCode = RoleConstants.Admin };
        var staff = new Staff { StaffId = 2, Role = adminRole, AccountStatus = AccountStatusConstants.Active };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        _staffRepoMock
            .Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Only 1 admin active

        var handler = new UpdateStaffStatusCommandHandler(_staffRepoMock.Object);
        var command = new UpdateStaffStatusCommand(2, AccountStatusConstants.Suspended, "Testing suspend", 99);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. DeleteStaffCommandHandler Tests
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteStaff_ValidModerator_SoftDeletesSuccessfully()
    {
        // Arrange
        var modRole = new Role { RoleId = 2, RoleCode = RoleConstants.CommunityModerator };
        var staff = new Staff { StaffId = 7, Role = modRole, AccountStatus = AccountStatusConstants.Active };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        var handler = new DeleteStaffCommandHandler(_staffRepoMock.Object);
        var command = new DeleteStaffCommand(7, "Leaving organization", 1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);

        _staffRepoMock.Verify(r => r.SoftDeleteAsync(7, "Leaving organization", 1, It.IsAny<CancellationToken>()), Times.Once);
        _staffRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteStaff_SelfDelete_ThrowsForbiddenException()
    {
        // Arrange - Admin cannot self-delete
        var handler = new DeleteStaffCommandHandler(_staffRepoMock.Object);
        var command = new DeleteStaffCommand(1, "Accidental", 1);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteStaff_LastAdmin_ThrowsConflictException()
    {
        // Arrange
        var adminRole = new Role { RoleId = 1, RoleCode = RoleConstants.Admin };
        var staff = new Staff { StaffId = 2, Role = adminRole, AccountStatus = AccountStatusConstants.Active };

        _staffRepoMock
            .Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staff);

        _staffRepoMock
            .Setup(r => r.CountActiveAdminsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Last admin

        var handler = new DeleteStaffCommandHandler(_staffRepoMock.Object);
        var command = new DeleteStaffCommand(2, "Retirement", 99);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }
}
