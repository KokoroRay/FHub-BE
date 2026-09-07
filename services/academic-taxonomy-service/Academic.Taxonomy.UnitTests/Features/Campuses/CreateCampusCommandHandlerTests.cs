using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class CreateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly CreateCampusCommandHandler _handler;

    public CreateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new CreateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto { CampusId = c.CampusId, CampusName = c.CampusName });
    }

    [Fact]
    public async Task Handle_ShouldCreateCampus_WhenCampusNameIsUnique()
    {
        // Arrange
        var command = new CreateCampusCommand("FPT Saigon");
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("FPT Saigon", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        _campusRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()))
            .Callback<Campus, CancellationToken>((c, _) => c.CampusId = 1)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(1);
        result.CampusName.Should().Be("FPT Saigon");
        _campusRepoMock.Verify(r => r.AddAsync(It.Is<Campus>(c => c.CampusName == "FPT Saigon"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenCampusNameAlreadyExists()
    {
        // Arrange
        var command = new CreateCampusCommand("FPT Saigon");
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("FPT Saigon", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusName = "FPT Saigon" });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusAlreadyExistsException>()
            .WithMessage("*FPT Saigon*");

        _campusRepoMock.Verify(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
