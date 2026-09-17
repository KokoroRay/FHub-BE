using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Features.UserAccess.Commands;
using Identity.Application.Features.UserAccess.Queries;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Features;

public class UserAccessFeatureTests
{
    [Fact]
    public async Task AttachRoleToUser_WhenValid_ShouldAssignRole()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "staff@fpt.edu.vn", FullName = "Staff IT" };
        var role = new Role { RoleName = "Role_IT_Helpdesk" };
        context.Users.Add(user);
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new AttachRoleToUserCommandHandler(context);
        var request = new AttachRoleToUserRequest { RoleId = role.RoleId };

        // Act
        var result = await handler.Handle(new AttachRoleToUserCommand(user.UserId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.UserId);
        result.RoleId.Should().Be(role.RoleId);
        result.RoleName.Should().Be("Role_IT_Helpdesk");
    }

    [Fact]
    public async Task DetachRoleFromUser_WhenAssigned_ShouldRemoveRole()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "student@fpt.edu.vn", FullName = "Student Mod" };
        var role = new Role { RoleName = "Role_Community_Moderator" };
        context.Users.Add(user);
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
        await context.SaveChangesAsync();

        var handler = new DetachRoleFromUserCommandHandler(context);

        // Act
        var result = await handler.Handle(new DetachRoleFromUserCommand(user.UserId, role.RoleId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        context.UserRoles.Should().BeEmpty();
    }

    [Fact]
    public async Task AttachInlinePolicyToUser_WhenValid_ShouldAssignInlinePolicy()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "special@fpt.edu.vn", FullName = "Special Staff" };
        var policy = new Policy { PolicyName = "ManageCampuses", Description = "Special access" };
        context.Users.Add(user);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var handler = new AttachInlinePolicyToUserCommandHandler(context);
        var request = new AttachInlinePolicyToUserRequest { PolicyId = policy.PolicyId };

        // Act
        var result = await handler.Handle(new AttachInlinePolicyToUserCommand(user.UserId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.UserId);
        result.PolicyId.Should().Be(policy.PolicyId);
        result.PolicyName.Should().Be("ManageCampuses");
    }

    [Fact]
    public async Task DetachInlinePolicyFromUser_WhenAttached_ShouldRemoveSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn", FullName = "Regular User" };
        var policy = new Policy { PolicyName = "ManageCampuses" };
        context.Users.Add(user);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.UserPolicies.Add(new UserPolicy { UserId = user.UserId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new DetachInlinePolicyFromUserCommandHandler(context);

        // Act
        var result = await handler.Handle(new DetachInlinePolicyFromUserCommand(user.UserId, policy.PolicyId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        context.UserPolicies.Should().BeEmpty();
    }

    [Fact]
    public async Task GetUserEffectivePermissions_ShouldAggregateAllRolesAndInlinePolicies()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var p1 = new Policy { PolicyName = "LockUnlockThread" };
        var p2 = new Policy { PolicyName = "ModerateContent" };
        var p3 = new Policy { PolicyName = "AddEndorsementBadge" };
        var inlinePolicy = new Policy { PolicyName = "ManageCampuses" };
        context.Policies.AddRange(p1, p2, p3, inlinePolicy);
        await context.SaveChangesAsync();

        var roleMod = new Role { RoleName = "Role_Community_Moderator" };
        var roleRep = new Role { RoleName = "Role_School_Representative" };
        context.Roles.AddRange(roleMod, roleRep);
        await context.SaveChangesAsync();

        // Mod has p1, p2
        context.RolePolicies.AddRange(
            new RolePolicy { RoleId = roleMod.RoleId, PolicyId = p1.PolicyId },
            new RolePolicy { RoleId = roleMod.RoleId, PolicyId = p2.PolicyId }
        );

        // Rep has p3
        context.RolePolicies.Add(new RolePolicy { RoleId = roleRep.RoleId, PolicyId = p3.PolicyId });
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "poweruser@fpt.edu.vn",
            FullName = "Power User"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        // Attach roles
        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = roleMod.RoleId });
        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = roleRep.RoleId });
        // Attach inline policy
        context.UserPolicies.Add(new UserPolicy { UserId = user.UserId, PolicyId = inlinePolicy.PolicyId, IsGranted = true });
        await context.SaveChangesAsync();

        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetUserEffectivePermissionsQuery(user.UserId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.UserId);
        result.AssignedRoles.Should().HaveCount(2);
        result.InlinePolicies.Should().HaveCount(1);
        result.EffectivePolicies.Should().HaveCount(4);
        result.EffectivePolicies.Should().Contain(p => p.PolicyName == "LockUnlockThread" && p.SourceType == "Role");
        result.EffectivePolicies.Should().Contain(p => p.PolicyName == "ModerateContent" && p.SourceType == "Role");
        result.EffectivePolicies.Should().Contain(p => p.PolicyName == "AddEndorsementBadge" && p.SourceType == "Role");
        result.EffectivePolicies.Should().Contain(p => p.PolicyName == "ManageCampuses" && p.SourceType == "Inline");
    }

    [Fact]
    public async Task AttachRoleToUser_UserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new AttachRoleToUserCommandHandler(context);
        var request = new AttachRoleToUserRequest { RoleId = 1 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachRoleToUserCommand(9999, request), CancellationToken.None));
    }

    [Fact]
    public async Task AttachRoleToUser_RoleNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var handler = new AttachRoleToUserCommandHandler(context);
        var request = new AttachRoleToUserRequest { RoleId = 9999 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachRoleToUserCommand(user.UserId, request), CancellationToken.None));
    }

    [Fact]
    public async Task AttachRoleToUser_AlreadyAttached_ShouldReturnExistingIdempotently()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        var role = new Role { RoleName = "Role_Existing" };
        context.Users.Add(user);
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
        await context.SaveChangesAsync();

        var handler = new AttachRoleToUserCommandHandler(context);
        var request = new AttachRoleToUserRequest { RoleId = role.RoleId };

        // Act
        var result = await handler.Handle(new AttachRoleToUserCommand(user.UserId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.UserId);
        result.RoleId.Should().Be(role.RoleId);
        result.RoleName.Should().Be("Role_Existing");
    }

    [Fact]
    public async Task DetachRoleFromUser_UserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new DetachRoleFromUserCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DetachRoleFromUserCommand(9999, 1), CancellationToken.None));
    }

    [Fact]
    public async Task DetachRoleFromUser_NotAttached_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var handler = new DetachRoleFromUserCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DetachRoleFromUserCommand(user.UserId, 9999), CancellationToken.None));
    }

    [Fact]
    public async Task AttachInlinePolicyToUser_UserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new AttachInlinePolicyToUserCommandHandler(context);
        var request = new AttachInlinePolicyToUserRequest { PolicyId = 1 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachInlinePolicyToUserCommand(9999, request), CancellationToken.None));
    }

    [Fact]
    public async Task AttachInlinePolicyToUser_PolicyNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var handler = new AttachInlinePolicyToUserCommandHandler(context);
        var request = new AttachInlinePolicyToUserRequest { PolicyId = 9999 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachInlinePolicyToUserCommand(user.UserId, request), CancellationToken.None));
    }

    [Fact]
    public async Task AttachInlinePolicyToUser_AlreadyAttached_ShouldReturnExistingIdempotently()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        var policy = new Policy { PolicyName = "Policy_Existing" };
        context.Users.Add(user);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.UserPolicies.Add(new UserPolicy { UserId = user.UserId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new AttachInlinePolicyToUserCommandHandler(context);
        var request = new AttachInlinePolicyToUserRequest { PolicyId = policy.PolicyId };

        // Act
        var result = await handler.Handle(new AttachInlinePolicyToUserCommand(user.UserId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.UserId);
        result.PolicyId.Should().Be(policy.PolicyId);
        result.PolicyName.Should().Be("Policy_Existing");
    }

    [Fact]
    public async Task DetachInlinePolicyFromUser_UserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new DetachInlinePolicyFromUserCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DetachInlinePolicyFromUserCommand(9999, 1), CancellationToken.None));
    }

    [Fact]
    public async Task DetachInlinePolicyFromUser_NotAttached_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn" };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var handler = new DetachInlinePolicyFromUserCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DetachInlinePolicyFromUserCommand(user.UserId, 9999), CancellationToken.None));
    }

    [Fact]
    public async Task GetUserEffectivePermissions_UserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetUserEffectivePermissionsQueryHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetUserEffectivePermissionsQuery(9999), CancellationToken.None));
    }

    [Fact]
    public async Task GetUserRoles_WhenUserExists_ShouldReturnAssignedRoles()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role1 = new Role { RoleName = "PrimaryRole" };
        var role2 = new Role { RoleName = "SecondaryRole" };
        context.Roles.AddRange(role1, role2);
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "user.roles@fpt.edu.vn"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role1.RoleId });
        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role2.RoleId });
        await context.SaveChangesAsync();

        var handler = new GetUserRolesQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetUserRolesQuery(user.UserId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Select(r => r.RoleName).Should().Contain(new[] { "PrimaryRole", "SecondaryRole" });
    }

    [Fact]
    public async Task GetUserRoles_WhenUserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetUserRolesQueryHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetUserRolesQuery(9999), CancellationToken.None));
    }

    [Fact]
    public async Task GetUserInlinePolicies_WhenUserExists_ShouldReturnInlinePolicies()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new Policy { PolicyName = "SpecialInlinePolicy" };
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var user = new User { Email = "user.inline@fpt.edu.vn" };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        context.UserPolicies.Add(new UserPolicy { UserId = user.UserId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new GetUserInlinePoliciesQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetUserInlinePoliciesQuery(user.UserId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().ContainSingle(p => p.PolicyName == "SpecialInlinePolicy");
    }

    [Fact]
    public async Task GetUserInlinePolicies_WhenUserNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetUserInlinePoliciesQueryHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetUserInlinePoliciesQuery(9999), CancellationToken.None));
    }

    [Fact]
    public async Task DetachRoleFromUser_WhenMultipleRoles_ShouldRemoveSpecifiedRoleOnly()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role1 = new Role { RoleId = 1, RoleName = "Role1" };
        var role2 = new Role { RoleId = 2, RoleName = "Role2" };
        context.Roles.AddRange(role1, role2);
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "user.multi@fpt.edu.vn"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = 1 });
        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = 2 });
        await context.SaveChangesAsync();

        var handler = new DetachRoleFromUserCommandHandler(context);

        // Act: Detach Role 1
        var result = await handler.Handle(new DetachRoleFromUserCommand(user.UserId, 1), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var remainingRoles = await context.UserRoles.Where(ur => ur.UserId == user.UserId).ToListAsync();
        remainingRoles.Should().HaveCount(1);
        remainingRoles.First().RoleId.Should().Be(2);
    }
}
