using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Features.Campuses;

/// <summary>
/// Unit Tests cho CreateCampusCommandHandler.
/// Bao phủ: happy path, duplicate code, duplicate name, input normalization, address null/whitespace.
/// </summary>
public class CreateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly CreateCampusCommandHandler _handler;

    public CreateCampusCommandHandlerTests()
    {
        _handler = new CreateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        // Setup mapper mặc định: map entity → DTO
        _mapperMock
            .Setup(m => m.Map<CampusDto>(It.IsAny<Campus>()))
            .Returns((Campus c) => new CampusDto
            {
                CampusId   = c.CampusId,
                CampusCode = c.CampusCode,
                CampusName = c.CampusName,
                Address    = c.Address,
                IsActive   = c.IsActive,
                CreatedAt  = c.CreatedAt
            });
    }

    // ─── HAPPY PATH ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ShouldCreateCampus_WhenCodeAndNameAreUnique()
    {
        // Arrange
        var command = new CreateCampusCommand("FPTHCM", "FPT TP Ho Chi Minh", "Lô E2a-7, D1, TP.HCM");
        SetupNoConflict("FPTHCM", "FPT TP Ho Chi Minh");
        SetupAddCallback();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.CampusId.Should().Be(1);
        result.CampusCode.Should().Be("FPTHCM");  // uppercase được enforce
        result.CampusName.Should().Be("FPT TP Ho Chi Minh");
        result.IsActive.Should().BeTrue();
        _campusRepoMock.Verify(r => r.AddAsync(
            It.Is<Campus>(c => c.CampusCode == "FPTHCM" && c.CampusName == "FPT TP Ho Chi Minh"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldNormalizeCampusCode_ToUppercase()
    {
        // Arrange: code lowercase → handler phải uppercase
        var command = new CreateCampusCommand("fpthcm", "FPT HCM", null);
        SetupNoConflict("FPTHCM", "FPT HCM");
        SetupAddCallback();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert: CampusCode phải là "FPTHCM" (uppercase)
        _campusRepoMock.Verify(r => r.AddAsync(
            It.Is<Campus>(c => c.CampusCode == "FPTHCM"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldSetAddressToNull_WhenAddressIsWhitespace()
    {
        // Arrange: address chỉ là khoảng trắng → phải lưu null
        var command = new CreateCampusCommand("FPTDN", "FPT Da Nang", "   ");
        SetupNoConflict("FPTDN", "FPT Da Nang");
        SetupAddCallback();

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _campusRepoMock.Verify(r => r.AddAsync(
            It.Is<Campus>(c => c.Address == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldTrimCampusNameAndAddress()
    {
        // Arrange: name và address có thừa khoảng trắng
        var command = new CreateCampusCommand("FPTHN", "  FPT Ha Noi  ", "  123 Xuan Thuy  ");
        SetupNoConflict("FPTHN", "FPT Ha Noi");
        SetupAddCallback();

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert: name và address phải được trim
        _campusRepoMock.Verify(r => r.AddAsync(
            It.Is<Campus>(c => c.CampusName == "FPT Ha Noi" && c.Address == "123 Xuan Thuy"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── CONFLICT CASES ──────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ShouldThrow_WhenCampusCodeAlreadyExists()
    {
        // Arrange: CampusCode "FPTHCM" đã tồn tại
        var command = new CreateCampusCommand("FPTHCM", "FPT Moi", null);
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("FPTHCM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT HCM Cu" });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert: 409 Conflict, phân biệt rõ "code" bị trùng
        var ex = await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        ex.Which.FieldName.Should().Be("code");
        ex.Which.Value.Should().Be("FPTHCM");
        ex.Which.Message.Should().Contain("code");
        _campusRepoMock.Verify(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenCampusNameAlreadyExists()
    {
        // Arrange: Code chưa tồn tại nhưng Name đã bị trùng
        var command = new CreateCampusCommand("FPTHCM2", "FPT Ho Chi Minh", null);
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("FPTHCM2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("FPT Ho Chi Minh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT Ho Chi Minh" });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert: 409 Conflict, phân biệt rõ "name" bị trùng
        var ex = await act.Should().ThrowAsync<CampusAlreadyExistsException>();
        ex.Which.FieldName.Should().Be("name");
        ex.Which.Value.Should().Be("FPT Ho Chi Minh");
        _campusRepoMock.Verify(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── HELPER METHODS ──────────────────────────────────────────────────────

    private void SetupNoConflict(string code, string name)
    {
        _campusRepoMock.Setup(r => r.GetByCodeAsync(code, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Campus?)null);
        _campusRepoMock.Setup(r => r.GetByNameAsync(name, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Campus?)null);
    }

    private void SetupAddCallback()
    {
        _campusRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()))
            .Callback<Campus, CancellationToken>((c, _) => c.CampusId = 1)
            .Returns(Task.CompletedTask);
    }
}
