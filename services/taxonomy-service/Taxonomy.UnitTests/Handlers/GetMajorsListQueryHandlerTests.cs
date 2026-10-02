using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Interfaces;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class GetMajorsListQueryHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly GetMajorsListQueryHandler _handler;

    public GetMajorsListQueryHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new GetMajorsListQueryHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidQuery_ShouldReturnPagedResult()
    {
        // Arrange
        var query = new GetMajorsListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            SearchTerm = "Software",
            IsActive = true
        };

        var items = new List<Major>
        {
            new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true }
        };

        _majorRepoMock.Setup(x => x.GetPagedListAsync(1, 10, "Software", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 1));

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(10);
    }
}
