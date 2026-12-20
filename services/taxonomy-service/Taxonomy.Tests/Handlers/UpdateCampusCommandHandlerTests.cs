using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class UpdateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly UpdateCampusCommandHandler _handler;

    public UpdateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _handler = new UpdateCampusCommandHandler(_campusRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingCampus_ShouldUpdateAndReturnDto()
    {
        // Arrange
        var existingCampus = new Campus
        {
            CampusId = 10,
            CampusCode = "HCM01",
            CampusName = "Campus HCM Old",
            City = "HCM",
            IsActive = true
        };

        var command = new UpdateCampusCommand
        {
            CampusId = 10,
            CampusCode = "HCM01-NEW",
            CampusName = "Campus HCM New",
            City = "Ho Chi Minh City",
            Address = "District 9",
            Description = "Updated description",
            IsActive = true
        };

        _campusRepoMock.Setup(x => x.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCampus);

        _campusRepoMock.Setup(x => x.ExistsCodeAsync(command.CampusCode, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _campusRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(10);
        result.CampusCode.Should().Be("HCM01-NEW");
        result.CampusName.Should().Be("Campus HCM New");
        result.City.Should().Be("Ho Chi Minh City");

        _campusRepoMock.Verify(x => x.Update(It.IsAny<Campus>()), Times.Once);
        _campusRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NotFoundCampus_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new UpdateCampusCommand
        {
            CampusId = 999,
            CampusCode = "NOTFOUND",
            CampusName = "Nonexistent",
            City = "City"
        };

        _campusRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_DuplicateCampusCode_ShouldThrowConflictException()
    {
        // Arrange
        var existingCampus = new Campus { CampusId = 5, CampusCode = "DN01", CampusName = "Da Nang", City = "Da Nang" };
        var command = new UpdateCampusCommand { CampusId = 5, CampusCode = "EXISTING_CODE", CampusName = "Da Nang New", City = "Da Nang" };

        _campusRepoMock.Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCampus);

        _campusRepoMock.Setup(x => x.ExistsCodeAsync("EXISTING_CODE", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }
}
