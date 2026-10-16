using AutoMapper;
using Moq;
using Profile.Application.Features.Commands;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;
using Profile.Tests.Helpers;

namespace Profile.Tests.Handlers;

public sealed class UpdatePersonalInfoHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly Mock<IProfileLinkRepository> _linkRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdatePersonalInfoHandler CreateHandler() =>
        new(_profileRepoMock.Object, _linkRepoMock.Object, _mapper);

    private static UserProfile MakeProfile(long userId = 1) => new()
    {
        ProfileId = 10,
        UserId = userId,
        FullName = "Nguyen Van A",
        MutedTags = new List<MutedTag>(),
        ProfileLinks = new List<ProfileLink>(),
        DataExportRequests = new List<DataExportRequest>()
    };

    [Fact]
    public async Task Handle_UpdatesBioAndDisplayName_Successfully()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _linkRepoMock.Setup(r => r.GetByProfileIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ProfileLink>());
        _profileRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _linkRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

        var cmd = new UpdatePersonalInfoCommand(1, "Nick", "Test Bio", null, new List<LinkRequest>());
        var result = await CreateHandler().Handle(cmd, CancellationToken.None);

        Assert.Equal("Nick", profile.DisplayName);
        Assert.Equal("Test Bio", profile.Bio);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenProfileMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(
                new UpdatePersonalInfoCommand(99, null, null, null, new List<LinkRequest>()),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_SyncsLinks_Successfully()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _linkRepoMock.Setup(r => r.GetByProfileIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ProfileLink>());
        _profileRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _linkRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _linkRepoMock.Setup(r => r.AddAsync(It.IsAny<ProfileLink>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

        var links = new List<LinkRequest>
        {
            new("GitHub", "https://github.com/test", 1),
            new("LinkedIn", "https://linkedin.com/in/test", 2)
        };

        await CreateHandler().Handle(
            new UpdatePersonalInfoCommand(1, null, null, null, links),
            CancellationToken.None);

        _linkRepoMock.Verify(r => r.AddAsync(It.IsAny<ProfileLink>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}

public sealed class UpdateAcademicInfoHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdateAcademicInfoHandler CreateHandler() => new(_profileRepoMock.Object, _mapper);

    private static UserProfile MakeProfile() => new()
    {
        ProfileId = 10, UserId = 1, FullName = "Test",
        MutedTags = new List<MutedTag>(),
        ProfileLinks = new List<ProfileLink>(),
        DataExportRequests = new List<DataExportRequest>()
    };

    [Fact]
    public async Task Handle_UpdatesCampusAndMajor_Successfully()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var cmd = new UpdateAcademicInfoCommand(1, 5L, 3L, 7L, 6, 2026);
        await CreateHandler().Handle(cmd, CancellationToken.None);

        Assert.Equal(5L, profile.CampusId);
        Assert.Equal(3L, profile.MajorId);
        Assert.Equal(7L, profile.SpecializationId);
        Assert.Equal((short)6, profile.CurrentSemester);
        Assert.Equal((short)2026, profile.GraduationYear);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenProfileMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new UpdateAcademicInfoCommand(99, null, null, null, null, null), CancellationToken.None));
    }
}

public sealed class AddMutedTagHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly Mock<IMutedTagRepository> _mutedTagRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private AddMutedTagHandler CreateHandler() => new(_profileRepoMock.Object, _mutedTagRepoMock.Object, _mapper);

    private static UserProfile MakeProfile() => new() { ProfileId = 10, UserId = 1, FullName = "Test" };

    [Fact]
    public async Task Handle_AddsMutedTag_Successfully()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeProfile());
        _mutedTagRepoMock.Setup(r => r.GetAsync(10, 42, It.IsAny<CancellationToken>())).ReturnsAsync((MutedTag?)null);
        _mutedTagRepoMock.Setup(r => r.AddAsync(It.IsAny<MutedTag>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mutedTagRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().Handle(new AddMutedTagCommand(1, 42), CancellationToken.None);

        Assert.Equal(42, result.SemanticTagId);
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenTagAlreadyMuted()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeProfile());
        _mutedTagRepoMock.Setup(r => r.GetAsync(10, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MutedTag { MutedTagId = 1, ProfileId = 10, SemanticTagId = 42 });

        await Assert.ThrowsAsync<ProfileConflictException>(() =>
            CreateHandler().Handle(new AddMutedTagCommand(1, 42), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenProfileMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new AddMutedTagCommand(99, 1), CancellationToken.None));
    }
}

public sealed class RemoveMutedTagHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly Mock<IMutedTagRepository> _mutedTagRepoMock = new();

    private RemoveMutedTagHandler CreateHandler() => new(_profileRepoMock.Object, _mutedTagRepoMock.Object);

    [Fact]
    public async Task Handle_RemovesMutedTag_Successfully()
    {
        var profile = new UserProfile { ProfileId = 10, UserId = 1, FullName = "Test" };
        var tag = new MutedTag { MutedTagId = 5, ProfileId = 10, SemanticTagId = 42 };

        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _mutedTagRepoMock.Setup(r => r.GetAsync(10, 42, It.IsAny<CancellationToken>())).ReturnsAsync(tag);
        _mutedTagRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await CreateHandler().Handle(new RemoveMutedTagCommand(1, 42), CancellationToken.None);

        _mutedTagRepoMock.Verify(r => r.Remove(tag), Times.Once);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenTagNotMuted()
    {
        var profile = new UserProfile { ProfileId = 10, UserId = 1, FullName = "Test" };
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _mutedTagRepoMock.Setup(r => r.GetAsync(10, 99, It.IsAny<CancellationToken>())).ReturnsAsync((MutedTag?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new RemoveMutedTagCommand(1, 99), CancellationToken.None));
    }
}

public sealed class CreateDataExportRequestHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly Mock<IDataExportRequestRepository> _exportRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private CreateDataExportRequestHandler CreateHandler() =>
        new(_profileRepoMock.Object, _exportRepoMock.Object, _mapper);

    private static UserProfile MakeProfile() => new() { ProfileId = 10, UserId = 1, FullName = "Test" };

    [Fact]
    public async Task Handle_CreatesExportRequest_WithPendingStatus()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeProfile());
        _exportRepoMock.Setup(r => r.GetPendingByProfileIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync((DataExportRequest?)null);
        _exportRepoMock.Setup(r => r.AddAsync(It.IsAny<DataExportRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _exportRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().Handle(new CreateDataExportRequestCommand(1, "JSON"), CancellationToken.None);

        Assert.Equal("PENDING", result.Status);
        Assert.Equal("JSON", result.ExportFormat);
    }

    [Fact]
    public async Task Handle_ThrowsConflict_WhenPendingAlreadyExists()
    {
        var pending = new DataExportRequest { DataExportRequestId = 1, ProfileId = 10, Status = "PENDING" };
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeProfile());
        _exportRepoMock.Setup(r => r.GetPendingByProfileIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(pending);

        await Assert.ThrowsAsync<ProfileConflictException>(() =>
            CreateHandler().Handle(new CreateDataExportRequestCommand(1, "JSON"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenProfileMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new CreateDataExportRequestCommand(99, "JSON"), CancellationToken.None));
    }
}
