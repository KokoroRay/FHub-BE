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
using Identity.Application.Behaviors;
using Identity.Domain.Exceptions;

namespace Identity.UnitTests.Behaviors;

public class ValidationBehaviorTests
{
    public class SampleRequest : IRequest<string>
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task ValidationBehavior_WhenNoValidators_ShouldCallNext()
    {
        // Arrange
        var validators = new List<IValidator<SampleRequest>>();
        var behavior = new ValidationBehavior<SampleRequest, string>(validators);
        var request = new SampleRequest { Name = "Test" };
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
        var validatorMock = new Mock<IValidator<SampleRequest>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var validators = new List<IValidator<SampleRequest>> { validatorMock.Object };
        var behavior = new ValidationBehavior<SampleRequest, string>(validators);
        var request = new SampleRequest { Name = "ValidName" };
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
        var validatorMock = new Mock<IValidator<SampleRequest>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(failures));

        var validators = new List<IValidator<SampleRequest>> { validatorMock.Object };
        var behavior = new ValidationBehavior<SampleRequest, string>(validators);
        var request = new SampleRequest { Name = "" };
        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<AppValidationException>(() =>
            behavior.Handle(request, nextMock.Object, CancellationToken.None));

        ex.Errors.Should().ContainKey("Name");
        ex.Errors["Name"].Should().Contain("Name cannot be empty");
        nextMock.Verify(n => n(), Times.Never);
    }
}
