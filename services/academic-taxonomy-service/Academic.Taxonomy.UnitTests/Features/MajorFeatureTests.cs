using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Academic.Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Academic.Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features;

public class MajorFeatureTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly Mock<ICampusRepository> _campusRepoMock;

    public MajorFeatureTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _campusRepoMock = new Mock<ICampusRepository>();
    }

    [Fact]
    public async Task CreateMajor_ShouldSucceed_WhenValid()
    {
        // Arrange
        var handler = new CreateMajorCommandHandler(_majorRepoMock.Object, _campusRepoMock.Object);
        var request = new CreateMajorCommand(new CreateMajorDto { CampusId = 1, MajorName = "Software Engineering" });

        _campusRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusName = "FPT HCM" });
        _majorRepoMock.Setup(r => r.IsNameUniqueAsync("Software Engineering", 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _majorRepoMock.Setup(r => r.AddAsync(It.IsAny<Major>(), It.IsAny<CancellationToken>()))
            .Callback<Major, CancellationToken>((m, _) => m.MajorId = 10)
            .Returns(Task.CompletedTask);

        // Act
        var result = await handler.Handle(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(10);
        result.MajorName.Should().Be("Software Engineering");
        result.CampusName.Should().Be("FPT HCM");
    }

    [Fact]
    public async Task CreateMajor_ShouldThrowCampusNotFound_WhenCampusDoesNotExist()
    {
        var handler = new CreateMajorCommandHandler(_majorRepoMock.Object, _campusRepoMock.Object);
        var request = new CreateMajorCommand(new CreateMajorDto { CampusId = 99, MajorName = "SE" });

        _campusRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var act = async () => await handler.Handle(request, CancellationToken.None);
        await act.Should().ThrowAsync<CampusNotFoundException>();
    }

    [Fact]
    public async Task UpdateMajor_ShouldSucceed_WhenValid()
    {
        var handler = new UpdateMajorCommandHandler(_majorRepoMock.Object, _campusRepoMock.Object);
        var request = new UpdateMajorCommand(10, new UpdateMajorDto { CampusId = 1, MajorName = "AI" });

        var existingMajor = new Major
        {
            MajorId = 10,
            MajorCode = "OLD",
            MajorName = "Old Name",
            CampusMajors = new List<CampusMajor> { new CampusMajor { CampusId = 1, MajorId = 10 } }
        };

        _majorRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMajor);
        _campusRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusName = "FPT HCM" });
        _majorRepoMock.Setup(r => r.IsNameUniqueAsync("AI", 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await handler.Handle(request, CancellationToken.None);

        result.MajorName.Should().Be("AI");
        _majorRepoMock.Verify(r => r.UpdateAsync(It.Is<Major>(m => m.MajorName == "AI"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteMajor_ShouldThrowMajorInUse_WhenMajorIsUsedByCourseNodes()
    {
        var handler = new DeleteMajorCommandHandler(_majorRepoMock.Object);
        var request = new DeleteMajorCommand(10);

        _majorRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Major { MajorId = 10 });
        _majorRepoMock.Setup(r => r.IsInUseAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = async () => await handler.Handle(request, CancellationToken.None);
        await act.Should().ThrowAsync<MajorInUseException>();
    }

    [Fact]
    public async Task GetMajorsList_ShouldReturnMappedDtos()
    {
        var handler = new GetMajorsListQueryHandler(_majorRepoMock.Object);
        var request = new GetMajorsListQuery(null);

        var majors = new List<Major>
        {
            new Major
            {
                MajorId = 1,
                MajorName = "SE",
                CampusMajors = new List<CampusMajor>
                {
                    new CampusMajor { CampusId = 1, Campus = new Campus { CampusId = 1, CampusName = "FPT HCM" } }
                }
            },
            new Major
            {
                MajorId = 2,
                MajorName = "AI",
                CampusMajors = new List<CampusMajor>
                {
                    new CampusMajor { CampusId = 2, Campus = new Campus { CampusId = 2, CampusName = "FPT HN" } }
                }
            }
        };

        _majorRepoMock.Setup(r => r.GetAllAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(majors);

        var result = await handler.Handle(request, CancellationToken.None);

        result.Should().HaveCount(2);
        result.First().CampusName.Should().Be("FPT HCM");
    }
}
