using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class GetCampusByIdQueryHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly GetCampusByIdQueryHandler _handler;

    public GetCampusByIdQueryHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new GetCampusByIdQueryHandler(_campusRepoMock.Object, _mapperMock.Object);

        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto { CampusId = c.CampusId, CampusCode = c.CampusCode, CampusName = c.CampusName, IsActive = c.IsActive });
    }

    [Fact]
    public async Task Handle_ShouldReturnCampusDto_WhenCampusExists()
    {
        // Arrange
        var campus = new Campus { CampusId = 1, CampusCode = "FPTDN", CampusName = "FPT Da Nang", IsActive = true };
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campus);

        var query = new GetCampusByIdQuery(1);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(1);
        result.CampusName.Should().Be("FPT Da Nang");
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusNotFoundException_WhenCampusDoesNotExist()
    {
        // Arrange
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var query = new GetCampusByIdQuery(99);

        // Act
        var act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusNotFoundException>()
            .WithMessage("*99*");
    }
}
