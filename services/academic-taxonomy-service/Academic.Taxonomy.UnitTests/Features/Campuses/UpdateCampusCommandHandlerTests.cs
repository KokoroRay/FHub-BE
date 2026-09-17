using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

public class UpdateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly UpdateCampusCommandHandler _handler;

    public UpdateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new UpdateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        // Setup mapper trả về DTO từ Entity
        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto
            {
                CampusId = c.CampusId,
                CampusCode = c.CampusCode,
                CampusName = c.CampusName,
                Address = c.Address,
                IsActive = c.IsActive
            });
    }

    [Fact]
    public async Task Handle_ShouldUpdateCampus_WhenValidAndUniqueCodeAndName()
    {
        // Arrange
        var existingCampus = new Campus { CampusId = 1, CampusCode = "OLD", CampusName = "Old Campus", IsActive = true };
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCampus);
        // Code mới không trùng với campus khác
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("NEWCODE", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);
        // Name mới không trùng với campus khác
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("New Campus Name", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var command = new UpdateCampusCommand(1, "newcode", "New Campus Name", "123 Street", true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusCode.Should().Be("NEWCODE");
        result.CampusName.Should().Be("New Campus Name");
        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.CampusCode == "NEWCODE" && c.CampusName == "New Campus Name"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusNotFoundException_WhenCampusDoesNotExist()
    {
        // Arrange - Campus ID 99 không tồn tại
        _campusRepoMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);

        var command = new UpdateCampusCommand(99, "CODE", "Updated Name", null, true);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert - phải ném 404
        await act.Should().ThrowAsync<CampusNotFoundException>();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenCodeIsUsedByAnotherCampus()
    {
        // Arrange
        var currentCampus = new Campus { CampusId = 1, CampusCode = "CODE1", CampusName = "Campus 1" };
        var anotherCampus = new Campus { CampusId = 2, CampusCode = "CODE2", CampusName = "Campus 2" };

        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentCampus);
        // CampusCode "CODE2" đang thuộc campus khác (ID=2)
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("CODE2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(anotherCampus);

        var command = new UpdateCampusCommand(1, "code2", "Campus 1 Updated", null, true);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert - phải ném 409
        await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenNameIsUsedByAnotherCampus()
    {
        // Arrange
        var currentCampus = new Campus { CampusId = 1, CampusCode = "CODE1", CampusName = "Campus 1" };
        var anotherCampus = new Campus { CampusId = 2, CampusCode = "CODE2", CampusName = "Campus 2" };

        _campusRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentCampus);
        // Code mới không trùng
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("CODE1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentCampus); // Trả về chính nó → OK
        // CampusName "Campus 2" đang thuộc campus khác
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("Campus 2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(anotherCampus);

        var command = new UpdateCampusCommand(1, "code1", "Campus 2", null, true);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
