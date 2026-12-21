using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class CreateMajorCommandHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly CreateMajorCommandHandler _handler;

    public CreateMajorCommandHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new CreateMajorCommandHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateMajorAndReturnDto()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: "se",
            MajorName: "Software Engineering",
            Description: "Specialization in Software Development",
            IsActive: true
        );

        _majorRepoMock.Setup(x => x.ExistsCodeAsync("SE", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _majorRepoMock.Setup(x => x.AddAsync(It.IsAny<Major>(), It.IsAny<CancellationToken>()))
            .Callback<Major, CancellationToken>((m, _) => m.MajorId = 10)
            .Returns(Task.CompletedTask);

        _majorRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(10);
        result.MajorCode.Should().Be("SE");
        result.MajorName.Should().Be("Software Engineering");
        result.Description.Should().Be("Specialization in Software Development");
        result.IsActive.Should().BeTrue();

        _majorRepoMock.Verify(x => x.AddAsync(It.IsAny<Major>(), It.IsAny<CancellationToken>()), Times.Once);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateMajorCode_ShouldThrowConflictException()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: "SE",
            MajorName: "Software Engineering"
        );

        _majorRepoMock.Setup(x => x.ExistsCodeAsync("SE", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*SE*");

        _majorRepoMock.Verify(x => x.AddAsync(It.IsAny<Major>(), It.IsAny<CancellationToken>()), Times.Never);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
