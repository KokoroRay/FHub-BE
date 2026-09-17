using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Features.Policies.Commands;
using Identity.Application.Features.Policies.Queries;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Features;

public class PolicyFeatureTests
{
    [Fact]
    public async Task CreatePolicy_WithValidData_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new CreatePolicyCommandHandler(context);
        var request = new CreatePolicyRequest
        {
            PolicyName = "ManageSupportTickets",
            Description = "Allows managing support tickets"
        };

        // Act
        var result = await handler.Handle(new CreatePolicyCommand(request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PolicyId.Should().BeGreaterThan(0);
        result.PolicyName.Should().Be("ManageSupportTickets");
        result.Description.Should().Be("Allows managing support tickets");
    }

    [Fact]
    public async Task CreatePolicy_WithDuplicateName_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Policies.Add(new Policy { PolicyName = "ManageCampuses", Description = "Manage campus records" });
        await context.SaveChangesAsync();

        var handler = new CreatePolicyCommandHandler(context);
        var request = new CreatePolicyRequest
        {
            PolicyName = "managecampuses", // Case-insensitive duplicate
            Description = "Duplicate policy"
        };

        // Act
        Func<Task> act = async () => await handler.Handle(new CreatePolicyCommand(request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task GetPolicies_WithKeywordFilter_ShouldReturnMatchingPolicies()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Policies.AddRange(
            new Policy { PolicyName = "ModerateContent", Description = "Moderate user posts" },
            new Policy { PolicyName = "ManageUsers", Description = "Manage user accounts" },
            new Policy { PolicyName = "ViewAnalytics", Description = "View dashboard metrics" }
        );
        await context.SaveChangesAsync();

        var handler = new GetPoliciesQueryHandler(context);
        var query = new PolicyFilterQuery { Keyword = "Moderate", PageNumber = 1, PageSize = 10 };

        // Act
        var result = await handler.Handle(new GetPoliciesQuery(query), CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(p => p.PolicyName == "ModerateContent");
    }

    [Fact]
    public async Task GetPolicyById_WhenExists_ShouldReturnPolicyDto()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new Policy { PolicyName = "LockUnlockThread", Description = "Lock threads" };
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var handler = new GetPolicyByIdQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetPolicyByIdQuery(policy.PolicyId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PolicyName.Should().Be("LockUnlockThread");
    }

    [Fact]
    public async Task GetPolicyById_WhenNotExists_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new GetPolicyByIdQueryHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new GetPolicyByIdQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeletePolicy_WhenNotAttachedToAnyRoleOrUser_ShouldSucceed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new Policy { PolicyName = "TemporaryPolicy", Description = "Temp" };
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        var handler = new DeletePolicyCommandHandler(context);

        // Act
        var result = await handler.Handle(new DeletePolicyCommand(policy.PolicyId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        context.Policies.Find(policy.PolicyId).Should().BeNull();
    }

    [Fact]
    public async Task DeletePolicy_WhenAttachedToRole_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var role = new Role { RoleName = "Role_Helpdesk" };
        var policy = new Policy { PolicyName = "ViewTickets" };
        context.Roles.Add(role);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.RolePolicies.Add(new RolePolicy { RoleId = role.RoleId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new DeletePolicyCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DeletePolicyCommand(policy.PolicyId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*currently attached to 1 role*");
    }

    [Fact]
    public async Task DeletePolicy_WhenAttachedToUserAsInline_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "user@fpt.edu.vn", FullName = "Test User" };
        var policy = new Policy { PolicyName = "InlineSpecial" };
        context.Users.Add(user);
        context.Policies.Add(policy);
        await context.SaveChangesAsync();

        context.UserPolicies.Add(new UserPolicy { UserId = user.UserId, PolicyId = policy.PolicyId });
        await context.SaveChangesAsync();

        var handler = new DeletePolicyCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DeletePolicyCommand(policy.PolicyId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*currently attached to*1 user*");
    }

    [Fact]
    public async Task DeletePolicy_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var handler = new DeletePolicyCommandHandler(context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeletePolicyCommand(9999), CancellationToken.None));
    }

    [Fact]
    public async Task GetPolicies_DescriptionFilterAndPaginationBounds_ShouldWorkCorrectly()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Policies.AddRange(
            new Policy { PolicyName = "PolA", Description = "Special description keyword" },
            new Policy { PolicyName = "PolB", Description = "Another unrelated text" }
        );
        await context.SaveChangesAsync();

        var handler = new GetPoliciesQueryHandler(context);

        // 1. Match on Description
        var descResult = await handler.Handle(new GetPoliciesQuery(new PolicyFilterQuery { Keyword = "Special description", PageNumber = 0, PageSize = 0 }), CancellationToken.None);
        descResult.Items.Should().ContainSingle(p => p.PolicyName == "PolA");
        descResult.PageNumber.Should().Be(1);
        descResult.PageSize.Should().Be(20);

        // 2. PageSize > 100 clamped to 100
        var largePageResult = await handler.Handle(new GetPoliciesQuery(new PolicyFilterQuery { PageNumber = 1, PageSize = 500 }), CancellationToken.None);
        largePageResult.PageSize.Should().Be(100);
        largePageResult.TotalCount.Should().Be(2);
    }
}
