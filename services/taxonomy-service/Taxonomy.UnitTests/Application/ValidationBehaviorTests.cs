using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;
using Taxonomy.Application.Behaviors;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.UnitTests.Application;

public class ValidationBehaviorTests
{
    public class SampleCommand : IRequest<string>
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task Handle_WhenNoValidators_ShouldCallNext()
    {
        var validators = Enumerable.Empty<IValidator<SampleCommand>>();
        var behavior = new ValidationBehavior<SampleCommand, string>(validators);
        var command = new SampleCommand { Name = "Valid" };

        RequestHandlerDelegate<string> next = (ct) => Task.FromResult("Success");

        var result = await behavior.Handle(command, next, CancellationToken.None);
        result.Should().Be("Success");
    }

    [Fact]
    public async Task Handle_WhenValidatorsPass_ShouldCallNext()
    {
        var mockValidator = new Mock<IValidator<SampleCommand>>();
        mockValidator.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var validators = new[] { mockValidator.Object };
        var behavior = new ValidationBehavior<SampleCommand, string>(validators);
        var command = new SampleCommand { Name = "Valid" };

        RequestHandlerDelegate<string> next = (ct) => Task.FromResult("Success");

        var result = await behavior.Handle(command, next, CancellationToken.None);
        result.Should().Be("Success");
    }

    [Fact]
    public async Task Handle_WhenValidatorsFail_ShouldThrowValidationException()
    {
        var failure = new ValidationFailure("Name", "Name is required");
        var mockValidator = new Mock<IValidator<SampleCommand>>();
        mockValidator.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { failure }));

        var validators = new[] { mockValidator.Object };
        var behavior = new ValidationBehavior<SampleCommand, string>(validators);
        var command = new SampleCommand { Name = "" };

        RequestHandlerDelegate<string> next = (ct) => Task.FromResult("Success");

        var ex = await Assert.ThrowsAsync<Taxonomy.Domain.Exceptions.ValidationException>(() =>
            behavior.Handle(command, next, CancellationToken.None));

        ex.Errors.Should().ContainKey("Name");
        ex.Errors["Name"].Should().Contain("Name is required");
    }
}
