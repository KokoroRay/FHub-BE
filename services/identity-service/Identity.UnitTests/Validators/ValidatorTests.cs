using FluentAssertions;
using Xunit;
using Identity.Application.DTOs;
using Identity.Application.Validators;

namespace Identity.UnitTests.Validators;

public class ValidatorTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("ab", false)] // < 3 chars
    [InlineData("Valid_Policy:Name-1", true)]
    [InlineData("Invalid Name With Spaces", false)]
    public void CreatePolicyValidator_ValidationRules(string name, bool expectedIsValid)
    {
        var validator = new CreatePolicyValidator();
        var request = new CreatePolicyRequest { PolicyName = name, Description = "Desc" };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("ro", false)] // < 3 chars
    [InlineData("Role_Admin-1", true)]
    [InlineData("Role Name With Spaces", false)]
    public void CreateRoleValidator_ValidationRules(string name, bool expectedIsValid)
    {
        var validator = new CreateRoleValidator();
        var request = new CreateRoleRequest { RoleName = name, Description = "Desc" };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(5, true)]
    public void AttachPolicyToRoleValidator_ValidationRules(int policyId, bool expectedIsValid)
    {
        var validator = new AttachPolicyToRoleValidator();
        var request = new AttachPolicyToRoleRequest { PolicyId = policyId };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-5, false)]
    [InlineData(10, true)]
    public void AttachRoleToUserValidator_ValidationRules(int roleId, bool expectedIsValid)
    {
        var validator = new AttachRoleToUserValidator();
        var request = new AttachRoleToUserRequest { RoleId = roleId };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-10, false)]
    [InlineData(1, true)]
    public void AttachInlinePolicyToUserValidator_ValidationRules(int policyId, bool expectedIsValid)
    {
        var validator = new AttachInlinePolicyToUserValidator();
        var request = new AttachInlinePolicyToUserRequest { PolicyId = policyId };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("ro", false)]
    [InlineData("Valid_Role-Name", true)]
    [InlineData("Role with space", false)]
    public void UpdateRoleValidator_ValidationRules(string name, bool expectedIsValid)
    {
        var validator = new UpdateRoleValidator();
        var request = new UpdateRoleRequest { RoleName = name, Description = "Updated description" };

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedIsValid);
    }
}
