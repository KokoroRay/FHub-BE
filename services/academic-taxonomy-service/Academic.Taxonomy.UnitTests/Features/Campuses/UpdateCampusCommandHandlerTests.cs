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

/// <summary>
/// Unit Tests cho UpdateCampusCommandHandler.
/// Bao phủ: happy path, not found, code conflict với campus khác, name conflict với campus khác,
/// giữ nguyên code/name của chính nó, normalize, set UpdatedAt, toggle IsActive.
/// </summary>
public class UpdateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly UpdateCampusCommandHandler _handler;

    public UpdateCampusCommandHandlerTests()
    {
        _handler = new UpdateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto
            {
                CampusId   = c.CampusId,
                CampusCode = c.CampusCode,
                CampusName = c.CampusName,
                Address    = c.Address,
                IsActive   = c.IsActive,
                UpdatedAt  = c.UpdatedAt
            });
    }

    // ─── HAPPY PATH ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ShouldUpdateCampus_WhenValidAndUniqueCodeAndName()
    {
        // Arrange
        var existing = new Campus { CampusId = 1, CampusCode = "OLD", CampusName = "Old Name", IsActive = true };
        SetupGetById(1, existing);
        SetupNoConflict("NEWCODE", "New Name", excludeId: 1);

        var command = new UpdateCampusCommand(1, "NEWCODE", "New Name", "New Address", true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.CampusCode.Should().Be("NEWCODE");
        result.CampusName.Should().Be("New Name");
        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.CampusCode == "NEWCODE" && c.CampusName == "New Name" && c.UpdatedAt != null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldAllowKeepingSameCodeAndName_ForSameCampus()
    {
        // Arrange: campus update giữ nguyên code và name của chính nó → không được báo conflict
        var existing = new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT HCM", IsActive = true };
        SetupGetById(1, existing);
        // GetByCode trả về chính campus đó (cùng ID) → không phải conflict
        _campusRepoMock.Setup(r => r.GetByCodeAsync("FPTHCM", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(existing);
        // GetByName trả về chính campus đó (cùng ID) → không phải conflict
        _campusRepoMock.Setup(r => r.GetByNameAsync("FPT HCM", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(existing);

        var command = new UpdateCampusCommand(1, "FPTHCM", "FPT HCM", "Updated Address", true);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert: không ném exception
        await act.Should().NotThrowAsync();
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldNormalizeCampusCode_ToUppercase()
    {
        var existing = new Campus { CampusId = 1, CampusCode = "OLD", CampusName = "Name", IsActive = true };
        SetupGetById(1, existing);
        SetupNoConflict("FPTHCM", "Name", excludeId: 1);

        await _handler.Handle(new UpdateCampusCommand(1, "fpthcm", "Name", null, true), CancellationToken.None);

        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.CampusCode == "FPTHCM"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldSetAddressToNull_WhenAddressIsWhitespace()
    {
        var existing = new Campus { CampusId = 1, CampusCode = "CODE", CampusName = "Name", IsActive = true };
        SetupGetById(1, existing);
        SetupNoConflict("CODE", "Name", excludeId: 1);

        await _handler.Handle(new UpdateCampusCommand(1, "CODE", "Name", "   ", true), CancellationToken.None);

        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.Address == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldToggleIsActive_WhenDeactivatingCampus()
    {
        // Arrange: Campus đang Active → deactivate (IsActive = false)
        var existing = new Campus { CampusId = 1, CampusCode = "CODE", CampusName = "Name", IsActive = true };
        SetupGetById(1, existing);
        SetupNoConflict("CODE", "Name", excludeId: 1);

        var command = new UpdateCampusCommand(1, "CODE", "Name", null, false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsActive.Should().BeFalse();
        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.IsActive == false),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldSetUpdatedAt_OnSuccessfulUpdate()
    {
        var existing = new Campus { CampusId = 1, CampusCode = "CODE", CampusName = "Name", IsActive = true, UpdatedAt = null };
        SetupGetById(1, existing);
        SetupNoConflict("CODE", "Name", excludeId: 1);

        await _handler.Handle(new UpdateCampusCommand(1, "CODE", "Name", null, true), CancellationToken.None);

        _campusRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Campus>(c => c.UpdatedAt.HasValue),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── NOT FOUND ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ShouldThrowCampusNotFoundException_WhenCampusDoesNotExist()
    {
        // Arrange: ID 99 không tồn tại
        _campusRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Campus?)null);

        var act = async () => await _handler.Handle(new UpdateCampusCommand(99, "CODE", "Name", null, true), CancellationToken.None);

        await act.Should().ThrowAsync<CampusNotFoundException>()
            .WithMessage("*99*");
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── CONFLICT CASES ──────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ShouldThrow_WhenCodeIsUsedByDifferentCampus()
    {
        var existing    = new Campus { CampusId = 1, CampusCode = "CODE1", CampusName = "Campus 1" };
        var otherCampus = new Campus { CampusId = 2, CampusCode = "CODE2", CampusName = "Campus 2" };
        SetupGetById(1, existing);
        // CODE2 đã thuộc campus ID=2
        _campusRepoMock.Setup(r => r.GetByCodeAsync("CODE2", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(otherCampus);

        var act = async () => await _handler.Handle(new UpdateCampusCommand(1, "code2", "Campus 1", null, true), CancellationToken.None);

        var ex = await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        ex.Which.FieldName.Should().Be("code");
        ex.Which.Value.Should().Be("CODE2");
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenNameIsUsedByDifferentCampus()
    {
        var existing    = new Campus { CampusId = 1, CampusCode = "CODE1", CampusName = "Campus 1" };
        var otherCampus = new Campus { CampusId = 2, CampusCode = "CODE2", CampusName = "Campus 2" };
        SetupGetById(1, existing);
        // CODE1 không trùng với campus khác
        _campusRepoMock.Setup(r => r.GetByCodeAsync("CODE1", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(existing);
        // "Campus 2" đã thuộc campus ID=2
        _campusRepoMock.Setup(r => r.GetByNameAsync("Campus 2", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(otherCampus);

        var act = async () => await _handler.Handle(new UpdateCampusCommand(1, "CODE1", "Campus 2", null, true), CancellationToken.None);

        var ex = await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        ex.Which.FieldName.Should().Be("name");
        _campusRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── HELPER METHODS ──────────────────────────────────────────────────────

    private void SetupGetById(int id, Campus? campus) =>
        _campusRepoMock.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(campus);

    private void SetupNoConflict(string code, string name, int excludeId)
    {
        // GetByCode trả về null (không trùng với campus nào khác)
        _campusRepoMock.Setup(r => r.GetByCodeAsync(code, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Campus?)null);
        _campusRepoMock.Setup(r => r.GetByNameAsync(name, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Campus?)null);
    }
}
