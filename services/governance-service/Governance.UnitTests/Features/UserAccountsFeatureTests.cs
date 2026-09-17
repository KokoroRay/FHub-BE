using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using Governance.Application.DTOs;
using Governance.Application.DTOs.External;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.Features.UserManagement.Commands;
using Governance.Application.Features.UserManagement.Queries;
using Governance.Application.Interfaces.Clients;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Entities;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;
using Governance.UnitTests.Helpers;

namespace Governance.UnitTests.Features;

public class UserAccountsFeatureTests
{
    private readonly Mock<IIdentityServiceClient> _identityClientMock = new();
    private readonly Mock<IProfileServiceClient> _profileClientMock = new();
    private readonly Mock<IKafkaEventProducer> _kafkaProducerMock = new();

    [Fact]
    public async Task GetUserAccountsList_ShouldReturnUsersWithSanctionsOverlay()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var targetUserId = 10;

        // Seed an active sanction for target user
        context.UserSanctions.Add(new UserSanction
        {
            UserId = targetUserId,
            StaffId = 2,
            SanctionType = "Suspend",
            Reason = "Spamming offensive content",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(6)
        });
        await context.SaveChangesAsync();

        var query = new UserFilterQuery { PageNumber = 1, PageSize = 10 };
        var sampleUsers = new List<IdentityUserDto>
        {
            new() { UserId = targetUserId, Email = "baduser@fpt.edu.vn", FullName = "Bad User", Status = "Active", Roles = new List<string> { "Student" } },
            new() { UserId = 20, Email = "gooduser@fpt.edu.vn", FullName = "Good User", Status = "Active", Roles = new List<string> { "Student" } }
        };

        _identityClientMock
            .Setup(c => c.GetUsersAsync(It.IsAny<UserFilterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<IdentityUserDto>(sampleUsers, 2, 1, 10));

        var handler = new GetUserAccountsListQueryHandler(_identityClientMock.Object, context);

        // Act
        var result = await handler.Handle(new GetUserAccountsListQuery(query), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(2);

        var suspendedUser = result.Items[0];
        suspendedUser.UserId.Should().Be(targetUserId);
        suspendedUser.HasActiveSanctions.Should().BeTrue();
        suspendedUser.ActiveSanctionType.Should().Be("Suspend");
        suspendedUser.Status.Should().Be("Suspended");

        var regularUser = result.Items[1];
        regularUser.UserId.Should().Be(20);
        regularUser.HasActiveSanctions.Should().BeFalse();
        regularUser.Status.Should().Be("Active");
    }

    [Fact]
    public async Task GetUserAccountDetail_WhenUserExists_ShouldReturnFullDigitalDossier()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var userId = 15;

        context.UserSanctions.Add(new UserSanction
        {
            UserId = userId,
            StaffId = 2,
            SanctionType = "Mute",
            Reason = "Repeated toxic language in comments",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-2),
            EndDate = DateTime.UtcNow.AddDays(5)
        });

        context.Reports.Add(new Report
        {
            ReportId = 1,
            ReporterId = 3,
            TargetType = "User",
            TargetId = userId,
            ReasonCategory = "Harassment",
            Status = "Resolved"
        });

        context.ModerationRecords.Add(new ModerationRecord
        {
            ModerationRecordId = 1,
            TargetType = "User",
            TargetId = userId,
            ModeratorId = 2,
            ActionTaken = "MuteUser",
            Reason = "Harassment verified"
        });

        await context.SaveChangesAsync();

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = userId,
                Email = "student15@fpt.edu.vn",
                FullName = "Student Fifteen",
                Status = "Active",
                EmailVerified = true,
                Roles = new List<string> { "Student" },
                Permissions = new List<string> { "Read" }
            });

        _profileClientMock
            .Setup(c => c.GetProfileByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDto
            {
                UserId = userId,
                DisplayName = "Fifteen Pro",
                StudentCode = "SE181515",
                CampusId = 1,
                CampusName = "Da Nang",
                MajorId = 1,
                MajorName = "Software Engineering",
                KarmaScore = 200
            });

        var handler = new GetUserAccountDetailQueryHandler(_identityClientMock.Object, _profileClientMock.Object, context);

        // Act
        var result = await handler.Handle(new GetUserAccountDetailQuery(userId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(userId);
        result.DisplayName.Should().Be("Fifteen Pro");
        result.StudentCode.Should().Be("SE181515");
        result.Status.Should().Be("Muted");
        result.ActiveSanctions.Should().HaveCount(1);
        result.ReportsAgainstUserCount.Should().Be(1);
        result.ReportsAgainstUser.Should().HaveCount(1);
        result.ModerationRecords.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetUserAccountDetail_WhenUserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdentityUserDto?)null);

        var handler = new GetUserAccountDetailQueryHandler(_identityClientMock.Object, _profileClientMock.Object, context);

        // Act
        Func<Task> act = async () => await handler.Handle(new GetUserAccountDetailQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ApplyUserSanction_ValidRequest_ShouldCreateSanctionAndUpdateStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var targetUserId = 25;
        var staffId = 2;

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = targetUserId,
                Email = "student25@fpt.edu.vn",
                FullName = "Student Twenty Five",
                Roles = new List<string> { "Student" }
            });

        _identityClientMock
            .Setup(c => c.UpdateUserStatusAsync(targetUserId, "Suspended", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ApplyUserSanctionCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ApplySanctionRequest
        {
            SanctionType = "Suspend",
            Reason = "Severe cheating violations",
            DurationDays = 7
        };

        // Act
        var result = await handler.Handle(new ApplyUserSanctionCommand(targetUserId, staffId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(targetUserId);
        result.SanctionType.Should().Be("Suspend");
        result.IsActive.Should().BeTrue();
        result.DurationDays.Should().Be(7);
        result.EndDate.Should().NotBeNull();

        _identityClientMock.Verify(c => c.UpdateUserStatusAsync(targetUserId, "Suspended", It.IsAny<CancellationToken>()), Times.Once);
        _kafkaProducerMock.Verify(k => k.PublishAsync("governance.user-sanction.applied", It.IsAny<UserSanctionAppliedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApplyUserSanction_WhenTargetIsAdmin_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var adminUserId = 1;
        var staffId = 2;

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(adminUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = adminUserId,
                Email = "admin@fpt.edu.vn",
                FullName = "Super Admin",
                Roles = new List<string> { "Admin" }
            });

        var handler = new ApplyUserSanctionCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ApplySanctionRequest
        {
            SanctionType = "Suspend",
            Reason = "Attempt to sanction admin"
        };

        // Act
        Func<Task> act = async () => await handler.Handle(new ApplyUserSanctionCommand(adminUserId, staffId, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*administrators*");
    }

    [Fact]
    public async Task ApplyUserSanction_WhenStaffSanctionsThemselves_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var staffId = 2;

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(staffId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = staffId,
                Email = "staff@fpt.edu.vn",
                FullName = "Staff Member",
                Roles = new List<string> { "Staff" }
            });

        var handler = new ApplyUserSanctionCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ApplySanctionRequest
        {
            SanctionType = "Mute",
            Reason = "Self mute test"
        };

        // Act
        Func<Task> act = async () => await handler.Handle(new ApplyUserSanctionCommand(staffId, staffId, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*own accounts*");
    }

    [Fact]
    public async Task RevokeUserSanction_WhenActiveSanctionExists_ShouldRevokeAndRestoreStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var userId = 30;
        var staffId = 2;

        context.UserSanctions.Add(new UserSanction
        {
            UserId = userId,
            StaffId = staffId,
            SanctionType = "Mute",
            Reason = "Temporary mute",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(2)
        });
        await context.SaveChangesAsync();

        _identityClientMock
            .Setup(c => c.UpdateUserStatusAsync(userId, "Active", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new RevokeUserSanctionCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new RevokeSanctionRequest { Reason = "Appealed successfully" };

        // Act
        var result = await handler.Handle(new RevokeUserSanctionCommand(userId, staffId, request), CancellationToken.None);

        // Assert
        result.Should().BeTrue();

        var updatedSanction = await context.UserSanctions.FindAsync(1);
        updatedSanction.Should().NotBeNull();
        updatedSanction!.IsActive.Should().BeFalse();
        updatedSanction.RevokeReason.Should().Be("Appealed successfully");
        updatedSanction.RevokedByStaffId.Should().Be(staffId);

        _identityClientMock.Verify(c => c.UpdateUserStatusAsync(userId, "Active", It.IsAny<CancellationToken>()), Times.Once);
        _kafkaProducerMock.Verify(k => k.PublishAsync("governance.user-sanction.revoked", It.IsAny<UserSanctionRevokedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WipeUserData_WhenValidUser_ShouldWipeDataInComplianceWithGDPR()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var userId = 40;
        var adminId = 1;

        context.UserSanctions.Add(new UserSanction
        {
            UserId = userId,
            StaffId = 2,
            SanctionType = "Warn",
            Reason = "Warning",
            IsActive = true
        });
        await context.SaveChangesAsync();

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = userId,
                Email = "user40@fpt.edu.vn",
                FullName = "User Forty",
                Roles = new List<string> { "Student" }
            });

        _identityClientMock
            .Setup(c => c.WipeUserDataAsync(userId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _profileClientMock
            .Setup(c => c.WipeUserProfileAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new WipeUserDataCommandHandler(context, _identityClientMock.Object, _profileClientMock.Object, _kafkaProducerMock.Object);
        var request = new WipeUserDataRequest
        {
            Reason = "GDPR Right to be Forgotten",
            AdminPasswordConfirmation = "AdminSecret123"
        };

        // Act
        var result = await handler.Handle(new WipeUserDataCommand(userId, adminId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsWiped.Should().BeTrue();
        result.UserId.Should().Be(userId);

        _identityClientMock.Verify(c => c.WipeUserDataAsync(userId, request.Reason, It.IsAny<CancellationToken>()), Times.Once);
        _profileClientMock.Verify(c => c.WipeUserProfileAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _kafkaProducerMock.Verify(k => k.PublishAsync("governance.account.wiped", It.IsAny<AccountWipedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WipeUserData_WhenTargetIsAdmin_ShouldThrowForbiddenException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var adminUserId = 1;

        _identityClientMock
            .Setup(c => c.GetUserByIdAsync(adminUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserDto
            {
                UserId = adminUserId,
                Email = "admin@fpt.edu.vn",
                Roles = new List<string> { "Admin" }
            });

        var handler = new WipeUserDataCommandHandler(context, _identityClientMock.Object, _profileClientMock.Object, _kafkaProducerMock.Object);
        var request = new WipeUserDataRequest { Reason = "GDPR", AdminPasswordConfirmation = "Pass" };

        // Act
        Func<Task> act = async () => await handler.Handle(new WipeUserDataCommand(adminUserId, adminUserId, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*administrator*");
    }
}
