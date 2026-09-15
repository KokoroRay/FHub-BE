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

    [Fact]
    public async Task GetRoles_WithKeywordAndPagination_ShouldReturnFilteredPagedResult()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var r1 = new Role { RoleName = "Role_Admin_Lead", Description = "Lead Admin" };
        var r2 = new Role { RoleName = "Role_Student_Lead", Description = "Lead Student" };
        var r3 = new Role { RoleName = "Role_Teacher", Description = "Regular Teacher" };
        context.Roles.AddRange(r1, r2, r3);
        await context.SaveChangesAsync();

        var handler = new GetRolesQueryHandler(context);
        var filter = new RoleFilterQuery { Keyword = "lead", PageNumber = 1, PageSize = 10 };

        // Act
        var result = await handler.Handle(new GetRolesQuery(filter), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(2);
        result.Items.Should().HaveCount(2);
        result.Items.Should().Contain(r => r.RoleName == "Role_Admin_Lead");
        result.Items.Should().Contain(r => r.RoleName == "Role_Student_Lead");
    }

    [Fact]
    public async Task GetRoleById_WhenExists_ShouldReturnDetailWithPoliciesAndUsers()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new Policy { PolicyName = "ManageUsers" };
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var role = new Role { RoleName = "Role_Manager", Description = "Manager Role" };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        context.RolePolicies.Add(new RolePolicy { RoleId = role.RoleId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new GetRoleByIdQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetRoleByIdQuery(role.RoleId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.RoleId.Should().Be(role.RoleId);
        result.RoleName.Should().Be("Role_Manager");
        result.PoliciesCount.Should().Be(1);
        result.Policies.Should().ContainSingle(p => p.PolicyName == "ManageUsers");
    }

    [Fact]
    public async Task GetRoleById_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetRoleByIdQueryHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetRoleByIdQuery(9999), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteRole_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new DeleteRoleCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteRoleCommand(9999), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteRole_WhenDirectUsersAssigned_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_Direct_Users", IsSystemRole = false };
        var directUser = new User { Email = "direct@fpt.edu.vn", RoleId = role.RoleId };
        role.Users.Add(directUser);
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new DeleteRoleCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new DeleteRoleCommand(role.RoleId), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRole_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new UpdateRoleCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateRoleCommand(9999, new UpdateRoleRequest { RoleName = "Role_Any" }), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRole_SystemRoleKeepNameUpdateDescription_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Admin", Description = "Old admin desc", IsSystemRole = true };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new UpdateRoleCommandHandler(context);

        // Act
        var result = await handler.Handle(new UpdateRoleCommand(role.RoleId, new UpdateRoleRequest { RoleName = "Admin", Description = "Updated admin desc" }), CancellationToken.None);

        // Assert
        result.Description.Should().Be("Updated admin desc");
    }

    [Fact]
    public async Task UpdateRole_DuplicateNameOnOtherRole_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role1 = new Role { RoleName = "Role_First" };
        var role2 = new Role { RoleName = "Role_Second" };
        context.Roles.AddRange(role1, role2);
        await context.SaveChangesAsync();

        var handler = new UpdateRoleCommandHandler(context);

        // Act & Assert: try to rename role2 to "Role_First"
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new UpdateRoleCommand(role2.RoleId, new UpdateRoleRequest { RoleName = "role_first" }), CancellationToken.None));
    }

    [Fact]
    public async Task GetRoles_DescriptionFilterAndPaginationBounds_ShouldWorkCorrectly()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Roles.AddRange(
            new Role { RoleName = "RoleAlpha", Description = "Unique supervisor description" },
            new Role { RoleName = "RoleBeta", Description = "Another role" }
        );
        await context.SaveChangesAsync();

        var handler = new GetRolesQueryHandler(context);

        // 1. Match description
        var descResult = await handler.Handle(new GetRolesQuery(new RoleFilterQuery { Keyword = "supervisor", PageNumber = 0, PageSize = 0 }), CancellationToken.None);
        descResult.Items.Should().ContainSingle(r => r.RoleName == "RoleAlpha");
        descResult.PageNumber.Should().Be(1);
        descResult.PageSize.Should().Be(20);

        // 2. PageSize > 100 clamped
        var largeResult = await handler.Handle(new GetRolesQuery(new RoleFilterQuery { PageNumber = 1, PageSize = 500 }), CancellationToken.None);
        largeResult.PageSize.Should().Be(100);
        largeResult.TotalCount.Should().Be(2);
    }
}
