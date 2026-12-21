using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class SpecializationHandlersTests
{
    private readonly Mock<ISpecializationRepository> _specializationRepoMock;
    private readonly Mock<IMajorRepository> _majorRepoMock;

    public SpecializationHandlersTests()
    {
        _specializationRepoMock = new Mock<ISpecializationRepository>();
        _majorRepoMock = new Mock<IMajorRepository>();
    }

    // --- CREATE ---
    [Fact]
    public async Task CreateSpecialization_ValidCommand_ReturnsSpecializationDto()
    {
        // Arrange
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };
        _majorRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);
        _specializationRepoMock.Setup(r => r.ExistsCodeAsync(1, "SE_IS", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _specializationRepoMock.Setup(r => r.AddAsync(It.IsAny<Specialization>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _specializationRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new CreateSpecializationCommandHandler(_specializationRepoMock.Object, _majorRepoMock.Object);
        var command = new CreateSpecializationCommand(1, "SE_IS", "Information Systems", "IS Spec", true, 99);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.SpecializationCode.Should().Be("SE_IS");
        result.SpecializationName.Should().Be("Information Systems");
        result.MajorCode.Should().Be("SE");
        result.CreatedByStaffId.Should().Be(99);
        _specializationRepoMock.Verify(r => r.AddAsync(It.IsAny<Specialization>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateSpecialization_MajorNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _majorRepoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        var handler = new CreateSpecializationCommandHandler(_specializationRepoMock.Object, _majorRepoMock.Object);
        var command = new CreateSpecializationCommand(999, "SE_IS", "Information Systems");

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateSpecialization_DuplicateCode_ThrowsConflictException()
    {
        // Arrange
        var major = new Major { MajorId = 1, MajorCode = "SE" };
        _majorRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);
        _specializationRepoMock.Setup(r => r.ExistsCodeAsync(1, "SE_IS", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateSpecializationCommandHandler(_specializationRepoMock.Object, _majorRepoMock.Object);
        var command = new CreateSpecializationCommand(1, "SE_IS", "Information Systems");

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    // --- UPDATE ---
    [Fact]
    public async Task UpdateSpecialization_ValidCommand_ReturnsUpdatedDto()
    {
        // Arrange
        var spec = new Specialization
        {
            SpecializationId = 5,
            MajorId = 1,
            SpecializationCode = "SE_IS",
            SpecializationName = "Old Name",
            IsActive = true,
            Major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" }
        };

        _specializationRepoMock.Setup(r => r.GetByIdWithRelationsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spec);
        _specializationRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new UpdateSpecializationCommandHandler(_specializationRepoMock.Object);
        var command = new UpdateSpecializationCommand(5, "Updated Name", "New Description", false, 101);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.SpecializationName.Should().Be("Updated Name");
        result.Description.Should().Be("New Description");
        result.IsActive.Should().BeFalse();
        result.UpdatedByStaffId.Should().Be(101);
        _specializationRepoMock.Verify(r => r.Update(spec), Times.Once);
    }

    [Fact]
    public async Task UpdateSpecialization_NotFound_ThrowsNotFoundException()
    {
        // Arrange
        _specializationRepoMock.Setup(r => r.GetByIdWithRelationsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Specialization?)null);

        var handler = new UpdateSpecializationCommandHandler(_specializationRepoMock.Object);
        var command = new UpdateSpecializationCommand(999, "Updated Name");

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    // --- DELETE ---
    [Fact]
    public async Task DeleteSpecialization_NoCurricula_ReturnsTrue()
    {
        // Arrange
        var spec = new Specialization { SpecializationId = 7, SpecializationCode = "SE_AI" };
        _specializationRepoMock.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spec);
        _specializationRepoMock.Setup(r => r.HasLinkedCurriculaAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _specializationRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new DeleteSpecializationCommandHandler(_specializationRepoMock.Object);
        var command = new DeleteSpecializationCommand(7);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _specializationRepoMock.Verify(r => r.Delete(spec), Times.Once);
    }

    [Fact]
    public async Task DeleteSpecialization_NotFound_ThrowsNotFoundException()
    {
        // Arrange
        _specializationRepoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Specialization?)null);

        var handler = new DeleteSpecializationCommandHandler(_specializationRepoMock.Object);
        var command = new DeleteSpecializationCommand(999);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteSpecialization_HasLinkedCurricula_ThrowsConflictException()
    {
        // Arrange
        var spec = new Specialization { SpecializationId = 7, SpecializationCode = "SE_AI" };
        _specializationRepoMock.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spec);
        _specializationRepoMock.Setup(r => r.HasLinkedCurriculaAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new DeleteSpecializationCommandHandler(_specializationRepoMock.Object);
        var command = new DeleteSpecializationCommand(7);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    // --- GET LIST ---
    [Fact]
    public async Task GetSpecializationsList_ReturnsPagedResult()
    {
        // Arrange
        var items = new List<Specialization>
        {
            new Specialization
            {
                SpecializationId = 1,
                MajorId = 1,
                SpecializationCode = "SE_IS",
                SpecializationName = "Information Systems",
                IsActive = true,
                Major = new Major { MajorCode = "SE", MajorName = "Software Engineering" },
                Curricula = new List<Curriculum> { new Curriculum { CurriculumId = 10 } }
            }
        };

        _specializationRepoMock.Setup(r => r.GetPagedListAsync(1, 20, "IS", 1, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 1));

        var handler = new GetSpecializationsListQueryHandler(_specializationRepoMock.Object);
        var query = new GetSpecializationsListQuery(1, 20, "IS", 1, true);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);
        result.Items[0].SpecializationCode.Should().Be("SE_IS");
        result.Items[0].CurriculaCount.Should().Be(1);
    }

    // --- GET BY ID ---
    [Fact]
    public async Task GetSpecializationById_Existing_ReturnsDetailDto()
    {
        // Arrange
        var spec = new Specialization
        {
            SpecializationId = 2,
            MajorId = 1,
            SpecializationCode = "SE_AI",
            SpecializationName = "Artificial Intelligence",
            IsActive = true,
            Major = new Major { MajorCode = "SE", MajorName = "Software Engineering" },
            Curricula = new List<Curriculum>
            {
                new Curriculum
                {
                    CurriculumId = 20,
                    CurriculumCode = "SE_AI_2024",
                    CurriculumName = "AI Curriculum 2024",
                    IsActive = true,
                    CurriculumCourses = new List<CurriculumCourse> { new CurriculumCourse() }
                }
            }
        };

        _specializationRepoMock.Setup(r => r.GetByIdWithRelationsAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(spec);

        var handler = new GetSpecializationByIdQueryHandler(_specializationRepoMock.Object);
        var query = new GetSpecializationByIdQuery(2);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.SpecializationCode.Should().Be("SE_AI");
        result.Curricula.Should().HaveCount(1);
        result.Curricula[0].CurriculumCode.Should().Be("SE_AI_2024");
        result.Curricula[0].TotalCourses.Should().Be(1);
    }

    [Fact]
    public async Task GetSpecializationById_NotFound_ThrowsNotFoundException()
    {
        // Arrange
        _specializationRepoMock.Setup(r => r.GetByIdWithRelationsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Specialization?)null);

        var handler = new GetSpecializationByIdQueryHandler(_specializationRepoMock.Object);
        var query = new GetSpecializationByIdQuery(999);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }
}
