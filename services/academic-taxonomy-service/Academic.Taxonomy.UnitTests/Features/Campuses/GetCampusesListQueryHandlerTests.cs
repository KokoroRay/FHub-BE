using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusesList;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class GetCampusesListQueryHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly GetCampusesListQueryHandler _handler;

    public GetCampusesListQueryHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new GetCampusesListQueryHandler(_campusRepoMock.Object, _mapperMock.Object);

        _mapperMock
            .Setup(m => m.Map<IEnumerable<CampusDto>>(It.IsAny<IEnumerable<Campus>>()))
            .Returns((IEnumerable<Campus> source) => source.Select(c => new CampusDto { CampusId = c.CampusId, CampusCode = c.CampusCode, CampusName = c.CampusName }));
    }

    [Fact]
    public async Task Handle_ShouldReturnCampusList_WhenCampusesExist()
    {
        // Arrange
        var mockCampuses = new List<Campus>
        {
            new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT HCM" },
            new Campus { CampusId = 2, CampusCode = "FPTHN", CampusName = "FPT Ha Noi" }
        };

        _campusRepoMock
            .Setup(r => r.GetAllAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockCampuses);

        var query = new GetCampusesListQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.First().CampusName.Should().Be("FPT HCM");
    }

    [Fact]
    public async Task Handle_ShouldReturnFilteredList_WhenSearchTermIsProvided()
    {
        // Arrange
        var mockCampuses = new List<Campus>
        {
            new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT HCM" }
        };

        _campusRepoMock
            .Setup(r => r.GetAllAsync("HCM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockCampuses);

        var query = new GetCampusesListQuery("HCM");

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().HaveCount(1);
        result.First().CampusName.Should().Be("FPT HCM");
    }
}
