using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class DeleteMajorCommandHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly DeleteMajorCommandHandler _handler;

    public DeleteMajorCommandHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new DeleteMajorCommandHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingMajorWithoutDependencies_ShouldDeleteSuccessfully()
    {
        // Arrange
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock.Setup(x => x.HasDependenciesAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _majorRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _handler.Handle(new DeleteMajorCommand(1), CancellationToken.None);

        // Assert
        _majorRepoMock.Verify(x => x.Delete(major), Times.Once);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistingMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        _majorRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteMajorCommand(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");

        _majorRepoMock.Verify(x => x.Delete(It.IsAny<Major>()), Times.Never);
    }

    [Fact]
    public async Task Handle_MajorWithDependencies_ShouldThrowConflictException()
    {
        // Arrange
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock.Setup(x => x.HasDependenciesAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteMajorCommand(1), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*associated with existing campuses or curricula*");

        _majorRepoMock.Verify(x => x.Delete(It.IsAny<Major>()), Times.Never);
    }
}
