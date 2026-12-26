using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class GetCampusByIdQueryHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly GetCampusByIdQueryHandler _handler;

    public GetCampusByIdQueryHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _handler = new GetCampusByIdQueryHandler(_campusRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingId_ShouldReturnCampusDto()
    {
        // Arrange
        var campus = new Campus { CampusId = 1, CampusCode = "HN01", CampusName = "Ha Noi Campus", City = "Ha Noi", IsActive = true };
        _campusRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);

        // Act
        var result = await _handler.Handle(new GetCampusByIdQuery(1), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(1);
        result.CampusCode.Should().Be("HN01");
        result.CampusName.Should().Be("Ha Noi Campus");
    }

    [Fact]
    public async Task Handle_NotFoundId_ShouldThrowNotFoundException()
    {
        // Arrange
        _campusRepoMock.Setup(x => x.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new GetCampusByIdQuery(99), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
