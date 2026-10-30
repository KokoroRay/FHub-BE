using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;
using Profile.Application.Behaviors;
using Profile.Domain.Exceptions;

namespace Profile.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    public sealed record SampleRequest(string Name) : IRequest<string>;

    [Fact]
    public async Task Handle_WhenNoValidators_CallsNext()
    {
        var behavior = new ValidationBehavior<SampleRequest, string>(Enumerable.Empty<IValidator<SampleRequest>>());
        var nextCalled = false;
        RequestHandlerDelegate<string> next = (ct) =>
        {
            nextCalled = true;
            return Task.FromResult("OK");
        };

        var result = await behavior.Handle(new SampleRequest("test"), next, CancellationToken.None);

        Assert.True(nextCalled);
        Assert.Equal("OK", result);
    }

    [Fact]
    public async Task Handle_WhenValidationPasses_CallsNext()
    {
        var validatorMock = new Mock<IValidator<SampleRequest>>();
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var behavior = new ValidationBehavior<SampleRequest, string>(new[] { validatorMock.Object });
        var nextCalled = false;
        RequestHandlerDelegate<string> next = (ct) =>
        {
            nextCalled = true;
            return Task.FromResult("OK");
        };

        var result = await behavior.Handle(new SampleRequest("test"), next, CancellationToken.None);

        Assert.True(nextCalled);
        Assert.Equal("OK", result);
    }

    [Fact]
    public async Task Handle_WhenValidationFails_ThrowsProfileValidationException()
    {
        var validatorMock = new Mock<IValidator<SampleRequest>>();
        var failure = new ValidationFailure("Name", "Name is required");
        validatorMock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<SampleRequest>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { failure }));

        var behavior = new ValidationBehavior<SampleRequest, string>(new[] { validatorMock.Object });
        RequestHandlerDelegate<string> next = (ct) => Task.FromResult("OK");

        var ex = await Assert.ThrowsAsync<ProfileValidationException>(() =>
            behavior.Handle(new SampleRequest(""), next, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("Name"));
    }
}
