using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.UnitTests.Domain;

public class DomainExceptionsAndEntitiesTests
{
    [Fact]
    public void AppValidationException_Properties_ShouldPopulateCorrectly()
    {
        var errors = new Dictionary<string, string[]>
        {
            { "Email", new[] { "Email is required", "Invalid format" } },
            { "Password", new[] { "Too short" } }
        };

        var ex = new AppValidationException(errors);

        ex.Errors.Should().BeEquivalentTo(errors);
        ex.Message.Should().Contain("One or more validation failures have occurred.");
    }

    [Fact]
    public void AppValidationException_DefaultConstructor_ShouldHaveEmptyDictionary()
    {
        var ex = new AppValidationException();
        ex.Errors.Should().BeEmpty();
    }

    [Fact]
    public void PagedResult_Calculation_ShouldComputePagesCorrectly()
    {
        var items = new List<string> { "item1", "item2" };
        var paged = new PagedResult<string>(items, count: 25, pageNumber: 2, pageSize: 10);

        paged.Items.Should().BeEquivalentTo(items);
        paged.TotalCount.Should().Be(25);
        paged.PageNumber.Should().Be(2);
        paged.PageSize.Should().Be(10);
        paged.TotalPages.Should().Be(3);
        paged.HasNext.Should().BeTrue();
        paged.HasPrevious.Should().BeTrue();

        // Default constructor
        var pagedDefault = new PagedResult<string>();
        pagedDefault.Items.Should().BeEmpty();

        // Edge case: page 1 of 1
        var pagedSingle = new PagedResult<string>(items, count: 2, pageNumber: 1, pageSize: 10);
        pagedSingle.TotalPages.Should().Be(1);
        pagedSingle.HasNext.Should().BeFalse();
        pagedSingle.HasPrevious.Should().BeFalse();
    }

    [Fact]
    public void EntityProperties_And_Constructors_ShouldWorkAsExpected()
    {
        var user = new User
        {
            UserId = 1,
            Email = "test@fpt.edu.vn",
            FullName = "Test",
            PasswordHash = "hash",
            GoogleId = "gid",
            Status = "Active",
            EmailVerified = true,
            RoleId = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            LastLoginAt = DateTime.UtcNow
        };

        var session = new ActiveSession
        {
            SessionId = 1,
            UserId = 1,
            SessionToken = "token",
            DeviceName = "Chrome",
            DeviceType = "Web",
            IpAddress = "127.0.0.1",
            LoginAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false,
            User = user
        };

        var rt = new RefreshToken
        {
            RefreshTokenId = 1,
            UserId = 1,
            Token = "token",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false,
            User = user
        };

        var reset = new PasswordResetToken
        {
            PasswordResetTokenId = 1,
            UserId = 1,
            Token = "token",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false,
            User = user
        };

        var role = new Role
        {
            RoleId = 1,
            RoleName = "Admin",
            Description = "Admin role",
            IsSystemRole = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var policy = new Policy
        {
            PolicyId = 1,
            PolicyName = "ManageUsers",
            Description = "Manage users",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var userRole = new UserRole { UserId = 1, RoleId = 1, User = user, Role = role };
        var userPolicy = new UserPolicy { UserId = 1, PolicyId = 1, User = user, Policy = policy };
        var rolePolicy = new RolePolicy { RoleId = 1, PolicyId = 1, Role = role, Policy = policy };

        user.UserId.Should().Be(1);
        session.SessionId.Should().Be(1);
        rt.RefreshTokenId.Should().Be(1);
        reset.PasswordResetTokenId.Should().Be(1);
        role.RoleId.Should().Be(1);
        policy.PolicyId.Should().Be(1);
        userRole.UserId.Should().Be(1);
        userPolicy.UserId.Should().Be(1);
        rolePolicy.RoleId.Should().Be(1);

        var logoutReq = new LogoutRequest { SessionId = 10, SessionToken = "token-xyz" };
        logoutReq.SessionId.Should().Be(10);
        logoutReq.SessionToken.Should().Be("token-xyz");

        // Test PagedResult with PageSize = 0
        var pagedZero = new PagedResult<string>(new List<string>(), count: 10, pageNumber: 1, pageSize: 0);
        pagedZero.TotalPages.Should().Be(10); // 10 / 1 = 10

        // Test RevokeSessionResponseDto and EffectivePolicyDto
        var revokeDto = new RevokeSessionResponseDto { Success = true, Message = "Session revoked" };
        revokeDto.Success.Should().BeTrue();
        revokeDto.Message.Should().Be("Session revoked");

        var effDto = new EffectivePolicyDto { PolicyId = 1, PolicyName = "ManageUsers", Description = "Desc", SourceType = "Role", SourceRoleName = "Admin" };
        effDto.PolicyId.Should().Be(1);
        effDto.SourceRoleName.Should().Be("Admin");
    }
}
