using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class CreateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly CreateCampusCommandHandler _handler;

    public CreateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _handler = new CreateCampusCommandHandler(_campusRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateCampusAndReturnDto()
    {
        // Arrange
        var command = new CreateCampusCommand
        {
            CampusCode = "HN01",
            CampusName = "Campus Ha Noi",
            City = "Ha Noi",
            Address = "Hoa Lac High-Tech Park",
            Description = "Main Campus",
            IsActive = true
        };

        _campusRepoMock.Setup(x => x.ExistsCodeAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _campusRepoMock.Setup(x => x.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()))
            .Callback<Campus, CancellationToken>((c, _) => c.CampusId = 1)
            .Returns(Task.CompletedTask);

        _campusRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(1);
        result.CampusCode.Should().Be("HN01");
        result.CampusName.Should().Be("Campus Ha Noi");
        result.City.Should().Be("Ha Noi");
        result.IsActive.Should().BeTrue();

        _campusRepoMock.Verify(x => x.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Once);
        _campusRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateCampusCode_ShouldThrowConflictException()
    {
        // Arrange
        var command = new CreateCampusCommand
        {
            CampusCode = "HN01",
            CampusName = "Campus Ha Noi",
            City = "Ha Noi"
        };

        _campusRepoMock.Setup(x => x.ExistsCodeAsync("HN01", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*HN01*");

        _campusRepoMock.Verify(x => x.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
        _campusRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
