using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class DeleteCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly DeleteCampusCommandHandler _handler;

    public DeleteCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _handler = new DeleteCampusCommandHandler(_campusRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ShouldDeleteCampus_WhenCampusExistsAndNotInUse()
    {
        // Arrange
        var campus = new Campus { CampusId = 1, CampusName = "Campus To Delete" };

        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);

        _campusRepoMock
            .Setup(r => r.IsInUseAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new DeleteCampusCommand(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _campusRepoMock.Verify(r => r.DeleteAsync(campus, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusNotFoundException_WhenCampusDoesNotExist()
    {
        // Arrange
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var command = new DeleteCampusCommand(99);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusNotFoundException>();
        _campusRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusInUseException_WhenCampusIsReferencedByMajors()
    {
        // Arrange
        var campus = new Campus { CampusId = 1, CampusName = "Active Campus" };

        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);

        _campusRepoMock
            .Setup(r => r.IsInUseAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new DeleteCampusCommand(1);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusInUseException>()
            .WithMessage("*referenced by active majors*");

        _campusRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
