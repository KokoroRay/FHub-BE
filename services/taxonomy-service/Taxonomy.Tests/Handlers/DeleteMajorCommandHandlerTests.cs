using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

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
    public async Task Handle_ExistingMajorWithoutAssociations_ShouldDeleteSuccessfully()
    {
        // Arrange
        var major = new Major { MajorId = 5, MajorCode = "IA", MajorName = "Information Assurance" };

        _majorRepoMock.Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock.Setup(x => x.HasLinkedAssociationsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _majorRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(new DeleteMajorCommand(5), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _majorRepoMock.Verify(x => x.Delete(major), Times.Once);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        _majorRepoMock.Setup(x => x.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteMajorCommand(99), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*99*");

        _majorRepoMock.Verify(x => x.Delete(It.IsAny<Major>()), Times.Never);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_MajorWithLinkedAssociations_ShouldThrowConflictException()
    {
        // Arrange
        var major = new Major { MajorId = 5, MajorCode = "SE", MajorName = "Software Engineering" };

        _majorRepoMock.Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock.Setup(x => x.HasLinkedAssociationsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteMajorCommand(5), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*linked*");

        _majorRepoMock.Verify(x => x.Delete(It.IsAny<Major>()), Times.Never);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
