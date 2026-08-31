using System;
using Xunit;
using FluentAssertions;
using Identity.Domain.Entities;

namespace Identity.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void User_Initialization_ShouldSetDefaultValuesCorrectly()
    {
        // Arrange & Act
        var user = new User
        {
            UserId = 1,
            RoleId = 2,
            Email = "student@fpt.edu.vn",
            FullName = "Nguyen Van A",
            EmailVerified = true,
            Status = "Active"
        };

        // Assert
        user.UserId.Should().Be(1);
        user.RoleId.Should().Be(2);
        user.Email.Should().Be("student@fpt.edu.vn");
        user.FullName.Should().Be("Nguyen Van A");
        user.EmailVerified.Should().BeTrue();
        user.Status.Should().Be("Active");
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
