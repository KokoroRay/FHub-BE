using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusList;
using Taxonomy.Domain.Entities;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class GetCampusListQueryHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly GetCampusListQueryHandler _handler;

    public GetCampusListQueryHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _handler = new GetCampusListQueryHandler(_campusRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidQuery_ShouldReturnPagedResult()
    {
        // Arrange
        var campuses = new List<Campus>
        {
            new Campus { CampusId = 1, CampusCode = "HN01", CampusName = "Ha Noi", City = "Ha Noi", IsActive = true },
            new Campus { CampusId = 2, CampusCode = "HCM01", CampusName = "HCM", City = "HCM", IsActive = true }
        };

        _campusRepoMock.Setup(x => x.GetPagedListAsync(1, 10, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((campuses, 2));

        var query = new GetCampusListQuery { PageNumber = 1, PageSize = 10 };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(2);
        result.Items.Should().HaveCount(2);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithSearchTermAndIsActive_ShouldPassFilterToRepository()
    {
        // Arrange
        var campuses = new List<Campus>
        {
            new Campus { CampusId = 1, CampusCode = "HN01", CampusName = "Ha Noi", City = "Ha Noi", IsActive = true }
        };

        _campusRepoMock.Setup(x => x.GetPagedListAsync(1, 10, "HN", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((campuses, 1));

        var query = new GetCampusListQuery { PageNumber = 1, PageSize = 10, SearchTerm = "HN", IsActive = true };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(1);
        result.Items.First().CampusCode.Should().Be("HN01");

        _campusRepoMock.Verify(x => x.GetPagedListAsync(1, 10, "HN", true, It.IsAny<CancellationToken>()), Times.Once);
    }
}
