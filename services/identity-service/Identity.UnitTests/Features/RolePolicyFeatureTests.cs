using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Features.RolePolicies.Commands;
using Identity.Application.Features.RolePolicies.Queries;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Features;

public class RolePolicyFeatureTests
{
    [Fact]
    public async Task AttachPolicyToRole_WhenValid_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_IT" };
        var policy = new Policy { PolicyName = "UpdateAccountStatus" };
        context.Roles.Add(role);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var handler = new AttachPolicyToRoleCommandHandler(context);
        var request = new AttachPolicyToRoleRequest { PolicyId = policy.PolicyId };

        // Act
        var result = await handler.Handle(new AttachPolicyToRoleCommand(role.RoleId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.RoleId.Should().Be(role.RoleId);
        result.PolicyId.Should().Be(policy.PolicyId);
        result.RoleName.Should().Be("Role_IT");
        result.PolicyName.Should().Be("UpdateAccountStatus");
    }

    [Fact]
    public async Task AttachPolicyToRole_WhenAlreadyAttached_ShouldBeIdempotent()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_IT" };
        var policy = new Policy { PolicyName = "UpdateAccountStatus" };
        context.Roles.Add(role);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.RolePolicies.Add(new RolePolicy { RoleId = role.RoleId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new AttachPolicyToRoleCommandHandler(context);
        var request = new AttachPolicyToRoleRequest { PolicyId = policy.PolicyId };

        // Act
        var result = await handler.Handle(new AttachPolicyToRoleCommand(role.RoleId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.RoleId.Should().Be(role.RoleId);
        result.PolicyId.Should().Be(policy.PolicyId);
    }

    [Fact]
    public async Task DetachPolicyFromRole_WhenAttached_ShouldRemoveSuccessfully()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_IT" };
        var policy = new Policy { PolicyName = "UpdateAccountStatus" };
        context.Roles.Add(role);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.RolePolicies.Add(new RolePolicy { RoleId = role.RoleId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new DetachPolicyFromRoleCommandHandler(context);

        // Act
        var result = await handler.Handle(new DetachPolicyFromRoleCommand(role.RoleId, policy.PolicyId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        context.RolePolicies.Should().BeEmpty();
    }

    [Fact]
    public async Task DetachPolicyFromRole_WhenNotAttached_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new DetachPolicyFromRoleCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DetachPolicyFromRoleCommand(1, 1), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetRolePolicies_ShouldReturnAllPoliciesOfRole()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_Helpdesk" };
        var p1 = new Policy { PolicyName = "ViewTickets" };
        var p2 = new Policy { PolicyName = "CloseTickets" };
        context.Roles.Add(role);
        context.Policies.AddRange(p1, p2);
        await context.SaveChangesAsync();

        context.RolePolicies.AddRange(
            new RolePolicy { RoleId = role.RoleId, PolicyId = p1.PolicyId },
            new RolePolicy { RoleId = role.RoleId, PolicyId = p2.PolicyId }
        );
        await context.SaveChangesAsync();

        var handler = new GetRolePoliciesQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetRolePoliciesQuery(role.RoleId), CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.PolicyName == "ViewTickets");
        result.Should().Contain(p => p.PolicyName == "CloseTickets");
    }

    [Fact]
    public async Task AttachPolicyToRole_RoleNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new AttachPolicyToRoleCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachPolicyToRoleCommand(9999, new AttachPolicyToRoleRequest { PolicyId = 1 }), CancellationToken.None));
    }

    [Fact]
    public async Task AttachPolicyToRole_PolicyNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "RoleTest" };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var handler = new AttachPolicyToRoleCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AttachPolicyToRoleCommand(role.RoleId, new AttachPolicyToRoleRequest { PolicyId = 9999 }), CancellationToken.None));
    }

    [Fact]
    public async Task GetRolePolicies_RoleNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetRolePoliciesQueryHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetRolePoliciesQuery(9999), CancellationToken.None));
    }
}
