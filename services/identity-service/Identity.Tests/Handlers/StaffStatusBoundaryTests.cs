using Identity.Application.DTOs.Staff;
using Identity.Application.Features.Commands.Staff.UpdateStaffStatus;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Moq;

namespace Identity.Tests.Handlers;

public sealed class StaffStatusBoundaryTests
{
    private readonly Mock<IStaffRepository> repository = new();
    private UpdateStaffStatusCommandHandler Handler => new(repository.Object);

    [Theory]
    [InlineData(0, "ACTIVE", "valid reason")]
    [InlineData(1, null, "valid reason")]
    [InlineData(1, "UNKNOWN", "valid reason")]
    [InlineData(1, "ACTIVE", null)]
    [InlineData(1, "ACTIVE", " ")]
    [InlineData(1, "ACTIVE", "1234")]
    public async Task Invalid_input_never_updates_account(long id, string? status, string? reason)
    {
        await Assert.ThrowsAsync<IdentityValidationException>(() => Handler.Handle(new(id, status!, reason!), default));
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("SUSPENDED")]
    [InlineData("LOCKED")]
    [InlineData("DELETED")]
    public async Task Administrator_cannot_deactivate_self(string status)
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => Handler.Handle(new(1, status, "valid reason", 1), default));
        repository.Verify(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Missing_deleted_and_missing_detail_have_distinct_errors()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Handler.Handle(new(1, "ACTIVE", "valid reason"), default));
        var employee = new Staff { StaffId = 1, AccountStatus = "DELETED" };
        repository.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        await Assert.ThrowsAsync<ConflictException>(() => Handler.Handle(new(1, "ACTIVE", "valid reason"), default));
        employee.AccountStatus = "ACTIVE";
        await Assert.ThrowsAsync<NotFoundException>(() => Handler.Handle(new(1, "ACTIVE", "valid reason"), default));
    }

    [Theory]
    [InlineData("SUSPENDED", 1, true)]
    [InlineData("LOCKED", 1, true)]
    [InlineData("DELETED", 1, true)]
    [InlineData("SUSPENDED", 2, false)]
    [InlineData("LOCKED", 2, false)]
    [InlineData("DELETED", 2, false)]
    public async Task Last_admin_protection_only_blocks_last_active_administrator(string status, int activeAdmins, bool blocked)
    {
        repository.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Staff { StaffId = 1, Role = new Role { RoleCode = "Admin" } });
        repository.Setup(x => x.CountActiveAdminsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(activeAdmins);
        repository.Setup(x => x.GetStaffDetailAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new StaffDetailDto());
        if (blocked)
        {
            await Assert.ThrowsAsync<ConflictException>(() => Handler.Handle(new(1, status, "valid reason", 2), default));
            repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        else
        {
            Assert.NotNull(await Handler.Handle(new(1, status, " valid reason ", 2), default));
            repository.Verify(x => x.UpdateAccountStatusAsync(1, status, "valid reason", It.IsAny<string>(), 2, It.IsAny<CancellationToken>()), Times.Once);
            repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public async Task Identical_status_is_idempotent_and_reactivation_resolves_role_from_repository()
    {
        var employee = new Staff { StaffId = 1, AccountStatus = "ACTIVE" };
        repository.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        repository.Setup(x => x.GetStaffDetailAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new StaffDetailDto());
        await Handler.Handle(new(1, " active ", "valid reason", 1), default);
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        employee.AccountStatus = "SUSPENDED";
        repository.Setup(x => x.GetRoleCodeByStaffIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync("Admin");
        await Handler.Handle(new(1, " active ", "valid reason", 1), default);
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
