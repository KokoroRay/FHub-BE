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

public class CreateCampusCommandHandlerTests
{
    private readonly Mock<ICampusRepository> _campusRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly CreateCampusCommandHandler _handler;

    public CreateCampusCommandHandlerTests()
    {
        _campusRepoMock = new Mock<ICampusRepository>();
        _mapperMock = new Mock<IMapper>();
        _handler = new CreateCampusCommandHandler(_campusRepoMock.Object, _mapperMock.Object);

        // Setup mapper để trả về DTO từ Entity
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
    public async Task Handle_ShouldCreateCampus_WhenCodeAndNameAreUnique()
    {
        // Arrange
        var command = new CreateCampusCommand("FPTHCM", "FPT Saigon", "Lô E2a-7, Đường D1, TP.HCM");

        // Không có campus nào trùng code
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("FPTHCM", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);
        // Không có campus nào trùng tên
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("FPT Saigon", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);
        // Simulate DB assign ID after AddAsync
        _campusRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()))
            .Callback<Campus, CancellationToken>((c, _) => c.CampusId = 1)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CampusId.Should().Be(1);
        result.CampusCode.Should().Be("FPTHCM");
        result.CampusName.Should().Be("FPT Saigon");
        _campusRepoMock.Verify(r =>
            r.AddAsync(It.Is<Campus>(c => c.CampusCode == "FPTHCM" && c.CampusName == "FPT Saigon"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenCampusCodeAlreadyExists()
    {
        // Arrange
        var command = new CreateCampusCommand("FPTHCM", "FPT Saigon Mới", null);
        // CampusCode đã tồn tại
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("FPTHCM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT Saigon" });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert - Phải ném CampusAlreadyExistsException
        await act.Should().ThrowAsync<CampusAlreadyExistsException>()
            .WithMessage("*FPTHCM*");
        _campusRepoMock.Verify(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowCampusAlreadyExistsException_WhenCampusNameAlreadyExists()
    {
        // Arrange
        var command = new CreateCampusCommand("FPTHCM2", "FPT Saigon", null);
        // Code chưa tồn tại nhưng Name đã tồn tại
        _campusRepoMock
            .Setup(r => r.GetByCodeAsync("FPTHCM2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Campus?)null);
        _campusRepoMock
            .Setup(r => r.GetByNameAsync("FPT Saigon", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Campus { CampusId = 1, CampusCode = "FPTHCM", CampusName = "FPT Saigon" });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<CampusAlreadyExistsException>()
            .WithMessage("*FPT Saigon*");
        _campusRepoMock.Verify(r => r.AddAsync(It.IsAny<Campus>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
