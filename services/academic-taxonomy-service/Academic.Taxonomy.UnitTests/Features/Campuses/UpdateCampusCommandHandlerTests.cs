using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class UpdateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly UpdateCampusCommandHandler _handler;

    public UpdateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new UpdateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto { CampusId = c.CampusId, CampusName = c.CampusName });
    }

    [Fact]
    public async Task Handle_ShouldUpdateCampus_WhenValidAndUniqueName()
    {
        // Arrange
        var existingCampus = new Campus { CampusId = 1, CampusName = "Old Campus Name" };
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCampus);

        _campusRepoMock
            .Setup(r => r.GetByNameAsync("New Campus Name", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var command = new UpdateCampusCommand(1, "New Campus Name");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusName.Should().Be("New Campus Name");
        _campusRepoMock.Verify(r => r.UpdateAsync(It.Is<Campus>(c => c.CampusName == "New Campus Name"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusNotFoundException_WhenCampusDoesNotExist()
    {
        // Arrange
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var command = new UpdateCampusCommand(99, "Updated Name");

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusNotFoundException>();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenNameIsUsedByAnotherCampus()
    {
        // Arrange
        var currentCampus = new Campus { CampusId = 1, CampusName = "Campus 1" };
        var anotherCampus = new Campus { CampusId = 2, CampusName = "Campus 2" };

        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentCampus);

        _campusRepoMock
            .Setup(r => r.GetByNameAsync("Campus 2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(anotherCampus);

        var command = new UpdateCampusCommand(1, "Campus 2");

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
