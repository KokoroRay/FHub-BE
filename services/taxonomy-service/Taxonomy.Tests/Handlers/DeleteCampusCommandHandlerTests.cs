using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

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
    public async Task Handle_ExistingCampus_ShouldDeleteAndReturnTrue()
    {
        // Arrange
        var campus = new Campus { CampusId = 100, CampusCode = "CT01", CampusName = "Can Tho", City = "Can Tho" };
        _campusRepoMock.Setup(x => x.GetByIdAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);
        _campusRepoMock.Setup(x => x.HasLinkedAssociationsAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _campusRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(new DeleteCampusCommand(100), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _campusRepoMock.Verify(x => x.Delete(campus), Times.Once);
        _campusRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_CampusWithLinkedMajors_ShouldThrowConflictException()
    {
        // Arrange
        var campus = new Campus { CampusId = 101, CampusCode = "HL", CampusName = "Hoa Lac", City = "Ha Noi" };
        _campusRepoMock.Setup(x => x.GetByIdAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);
        _campusRepoMock.Setup(x => x.HasLinkedAssociationsAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteCampusCommand(101), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*HL*linked to existing major records*");
        _campusRepoMock.Verify(x => x.Delete(It.IsAny<Campus>()), Times.Never);
        _campusRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_NotFoundCampus_ShouldThrowNotFoundException()
    {
        // Arrange
        _campusRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new DeleteCampusCommand(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        _campusRepoMock.Verify(x => x.Delete(It.IsAny<Campus>()), Times.Never);
    }
}
