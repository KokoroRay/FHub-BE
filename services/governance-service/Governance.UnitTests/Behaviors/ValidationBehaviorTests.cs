using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;
using Xunit;
using Governance.Application.Behaviors;
using Governance.Domain.Exceptions;

namespace Governance.UnitTests.Behaviors;

public class ValidationBehaviorTests
{
    public class SampleGovernanceRequest : IRequest<string>
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task ValidationBehavior_WhenNoValidators_ShouldCallNext()
    {
        // Arrange
        var validators = new List<IValidator<SampleGovernanceRequest>>();
        var behavior = new ValidationBehavior<SampleGovernanceRequest, string>(validators);
        var request = new SampleGovernanceRequest { Name = "Test" };
        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.Setup(n => n()).ReturnsAsync("Success");

        // Act
        var result = await behavior.Handle(request, nextMock.Object, CancellationToken.None);

        // Assert
        result.Should().Be("Success");
        nextMock.Verify(n => n(), Times.Once);
    }

    [Fact]
    public async Task ValidationBehavior_WhenValidationPasses_ShouldCallNext()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<SampleGovernanceRequest>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleGovernanceRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var validators = new List<IValidator<SampleGovernanceRequest>> { validatorMock.Object };
        var behavior = new ValidationBehavior<SampleGovernanceRequest, string>(validators);
        var request = new SampleGovernanceRequest { Name = "ValidName" };
        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.Setup(n => n()).ReturnsAsync("Success");

        // Act
        var result = await behavior.Handle(request, nextMock.Object, CancellationToken.None);

        // Assert
        result.Should().Be("Success");
        nextMock.Verify(n => n(), Times.Once);
    }

    [Fact]
    public async Task ValidationBehavior_WhenValidationFails_ShouldThrowAppValidationException()
    {
        // Arrange
        var failures = new List<ValidationFailure>
        {
            new ValidationFailure("Name", "Name cannot be empty"),
            new ValidationFailure("Name", "Name is required")
        };
        var validatorMock = new Mock<IValidator<SampleGovernanceRequest>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleGovernanceRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(failures));

        var validators = new List<IValidator<SampleGovernanceRequest>> { validatorMock.Object };
        var behavior = new ValidationBehavior<SampleGovernanceRequest, string>(validators);
        var request = new SampleGovernanceRequest { Name = "" };
        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<AppValidationException>(() =>
            behavior.Handle(request, nextMock.Object, CancellationToken.None));

        ex.Errors.Should().ContainKey("Name");
        ex.Errors["Name"].Should().Contain("Name cannot be empty");
        nextMock.Verify(n => n(), Times.Never);
    }
}
