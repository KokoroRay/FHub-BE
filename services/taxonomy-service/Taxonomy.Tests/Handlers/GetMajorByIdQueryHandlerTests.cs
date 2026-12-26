using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class GetMajorByIdQueryHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly GetMajorByIdQueryHandler _handler;

    public GetMajorByIdQueryHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new GetMajorByIdQueryHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingMajor_ShouldReturnDetailDtoWithRelations()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "SE Specialization",
            IsActive = true,
            CampusMajors = new List<CampusMajor>
            {
                new()
                {
                    CampusMajorId = 10,
                    CampusId = 1,
                    MajorId = 1,
                    IsActive = true,
                    Campus = new Campus { CampusId = 1, CampusCode = "HL", CampusName = "Hoa Lac", City = "Ha Noi", IsActive = true }
                }
            },
            Curricula = new List<Curriculum>
            {
                new()
                {
                    CurriculumId = 20,
                    CurriculumCode = "SE_K18",
                    CurriculumName = "SE Curriculum K18",
                    MajorId = 1,
                    IsActive = true
                }
            }
        };

        _majorRepoMock.Setup(x => x.GetByIdWithRelationsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        // Act
        var result = await _handler.Handle(new GetMajorByIdQuery(1), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(1);
        result.MajorCode.Should().Be("SE");
        result.LinkedCampusesCount.Should().Be(1);
        result.LinkedCurriculaCount.Should().Be(1);
        result.Campuses.Should().HaveCount(1);
        result.Campuses[0].CampusCode.Should().Be("HL");
        result.Curricula.Should().HaveCount(1);
        result.Curricula[0].CurriculumCode.Should().Be("SE_K18");
    }

    [Fact]
    public async Task Handle_NonExistentMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        _majorRepoMock.Setup(x => x.GetByIdWithRelationsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new GetMajorByIdQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");
    }
}
