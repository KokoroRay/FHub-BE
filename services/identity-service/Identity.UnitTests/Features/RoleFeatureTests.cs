using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Features.Roles.Commands;
using Identity.Application.Features.Roles.Queries;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Features;

public class RoleFeatureTests
{
    [Fact]
    public async Task CreateRole_WithoutInitialPolicies_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new CreateRoleCommandHandler(context);
        var request = new CreateRoleRequest
        {
            RoleName = "Role_Community_Moderator",
            Description = "Moderates discussions"
        };

        // Act
        var result = await handler.Handle(new CreateRoleCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.RoleId.Should().BeGreaterThan(0);
        result.RoleName.Should().Be("Role_Community_Moderator");
        result.PoliciesCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateRole_WithValidInitialPolicies_ShouldAttachThem()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var p1 = new Policy { PolicyName = "LockThread" };
        var p2 = new Policy { PolicyName = "PinThread" };
        context.Policies.AddRange(p1, p2);
        await context.SaveChangesAsync();

        var handler = new CreateRoleCommandHandler(context);
        var request = new CreateRoleRequest
        {
            RoleName = "Role_Moderator",
            Description = "Mod with policies",
            InitialPolicyIds = new List<int> { p1.PolicyId, p2.PolicyId }
        };

        // Act
        var result = await handler.Handle(new CreateRoleCommand(request), CancellationToken.None);

        // Assert
        result.PoliciesCount.Should().Be(2);
        result.Policies.Should().HaveCount(2);
        result.Policies.Should().Contain(p => p.PolicyName == "LockThread");
        result.Policies.Should().Contain(p => p.PolicyName == "PinThread");
    }

    [Fact]
    public async Task CreateRole_WithInvalidPolicyIds_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new CreateRoleCommandHandler(context);
        var request = new CreateRoleRequest
        {
            RoleName = "Role_Invalid",
            InitialPolicyIds = new List<int> { 999, 1000 }
        };

        // Act
        Func<Task> act = async () => await handler.Handle(new CreateRoleCommand(request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*following Policy IDs do not exist*");
    }

    [Fact]
    public async Task CreateRole_WithDuplicateName_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Roles.Add(new Role { RoleName = "Role_IT_Helpdesk" });
        await context.SaveChangesAsync();

        var handler = new CreateRoleCommandHandler(context);
        var request = new CreateRoleRequest { RoleName = "role_it_helpdesk" };

        // Act
        Func<Task> act = async () => await handler.Handle(new CreateRoleCommand(request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task UpdateRole_WhenValid_ShouldUpdateSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_Old", Description = "Old Description" };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new UpdateRoleCommandHandler(context);
        var request = new UpdateRoleRequest { RoleName = "Role_New", Description = "New Description" };

        // Act
        var result = await handler.Handle(new UpdateRoleCommand(role.RoleId, request), CancellationToken.None);

        // Assert
        result.RoleName.Should().Be("Role_New");
        result.Description.Should().Be("New Description");
    }

    [Fact]
    public async Task UpdateRole_WhenSystemRoleAndRenaming_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Admin", IsSystemRole = true };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new UpdateRoleCommandHandler(context);
        var request = new UpdateRoleRequest { RoleName = "SuperAdmin" };

        // Act
        Func<Task> act = async () => await handler.Handle(new UpdateRoleCommand(role.RoleId, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*System role 'Admin' cannot be renamed*");
    }

    [Fact]
    public async Task DeleteRole_WhenSystemRole_ShouldThrowBadRequestException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Admin", IsSystemRole = true };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new DeleteRoleCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DeleteRoleCommand(role.RoleId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*Core system role*cannot be deleted*");
    }

    [Fact]
    public async Task DeleteRole_WhenUsersAreAssigned_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_School_Rep", IsSystemRole = false };
        var user = new User { Email = "rep@fe.edu.vn", FullName = "School Rep" };
        context.Roles.Add(role);
        context.Users.Add(user);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
        await context.SaveChangesAsync();

        var handler = new DeleteRoleCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DeleteRoleCommand(role.RoleId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*currently assigned to 1 user*");
    }

    [Fact]
    public async Task DeleteRole_WhenNoUsersAssigned_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_Unused", IsSystemRole = false };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new DeleteRoleCommandHandler(context);

        // Act
        var result = await handler.Handle(new DeleteRoleCommand(role.RoleId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        context.Roles.Find(role.RoleId).Should().BeNull();
    }
}
