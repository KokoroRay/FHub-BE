using System.Text;
using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Commands.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class StudyMaterialHandlerTests
{
    private readonly Mock<IStudyMaterialRepository> _repository = new();
    private readonly Mock<IFileStorageService> _storageService = new();

    private StudyMaterialCommandHandlers CommandHandlers =>
        new(_repository.Object, _storageService.Object, TimeProvider.System);

    private StudyMaterialQueryHandlers QueryHandlers =>
        new(_repository.Object, _storageService.Object);

    private static byte[] SamplePdfBytes => "%PDF-1.5 fake pdf content"u8.ToArray();

    private StudyMaterial CreateSampleMaterial(
        long id = 10,
        long uploaderId = 1,
        string type = "FILE",
        string status = "PUBLISHED",
        bool deleted = false)
    {
        var material = new StudyMaterial
        {
            StudyMaterialId = id,
            UploaderUserId = uploaderId,
            CourseId = 100,
            Title = "Sample Material",
            Description = "Sample Description",
            MaterialType = type,
            FileName = type == "FILE" ? "lecture.pdf" : null,
            StorageObjectKey = type == "FILE" ? "202610/guid_lecture.pdf" : null,
            ExternalUrl = type == "LINK" ? "https://example.com/material" : null,
            MimeType = type == "FILE" ? "application/pdf" : null,
            FileSizeBytes = type == "FILE" ? 1024 : null,
            Status = status,
            DownloadCount = 5,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            DeletedAt = deleted ? DateTime.UtcNow : null
        };

        _repository.Setup(r => r.FindAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(material);
        return material;
    }

    #region Upload File Tests

    [Fact]
    public async Task Upload_valid_file_saves_to_storage_and_repository()
    {
        using var stream = new MemoryStream(SamplePdfBytes);
        var request = new UploadMaterialFileRequest(100, "Bài giảng Giải tích 1", "Mô tả", [1, 2]);
        var command = new UploadStudyMaterialFileCommand(1, request, stream, "lecture.pdf", "application/pdf", stream.Length);

        _storageService
            .Setup(s => s.SaveFileAsync(It.IsAny<Stream>(), "lecture.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync(("202610/stored_lecture.pdf", stream.Length));

        StudyMaterial? saved = null;
        _repository.Setup(r => r.Add(It.IsAny<StudyMaterial>())).Callback<StudyMaterial>(m => saved = m);

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.UploaderUserId);
        Assert.Equal(100, result.CourseId);
        Assert.Equal("Bài giảng Giải tích 1", result.Title);
        Assert.Equal("FILE", result.MaterialType);
        Assert.Equal("PUBLISHED", result.Status);
        Assert.Equal(new long[] { 1, 2 }, result.SemanticTagIds);
        Assert.Equal(0, result.DownloadCount);

        _storageService.Verify(s => s.SaveFileAsync(It.IsAny<Stream>(), "lecture.pdf", It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.SaveAsync(It.IsAny<StudyMaterial>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_file_with_spoofed_magic_bytes_throws_invalid_file_content()
    {
        // Fake bytes that do not start with %PDF
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Just some random text pretending to be PDF"));
        var request = new UploadMaterialFileRequest(100, "Fake Document", "Desc", null);
        var command = new UploadStudyMaterialFileCommand(1, request, stream, "fake.pdf", "application/pdf", stream.Length);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("INVALID_FILE_CONTENT", ex.Code);
        _storageService.Verify(s => s.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.SaveAsync(It.IsAny<StudyMaterial>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion

    #region Add Link Tests

    [Fact]
    public async Task Add_link_saves_study_material_with_null_file_properties()
    {
        var request = new AddMaterialLinkRequest(100, "Online Slide Link", "https://slides.example.com/c4", "Desc", [3]);
        var command = new AddStudyMaterialLinkCommand(1, request);

        StudyMaterial? saved = null;
        _repository.Setup(r => r.Add(It.IsAny<StudyMaterial>())).Callback<StudyMaterial>(m => saved = m);

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("LINK", result.MaterialType);
        Assert.Equal("https://slides.example.com/c4", result.ExternalUrl);
        Assert.Null(result.FileName);
        Assert.Null(result.FileSizeBytes);
        Assert.Null(result.MimeType);
        Assert.Equal(new long[] { 3 }, result.SemanticTagIds);

        _repository.Verify(r => r.SaveAsync(It.IsAny<StudyMaterial>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Update Metadata Tests

    [Fact]
    public async Task Update_metadata_success_by_uploader()
    {
        var existing = CreateSampleMaterial(10, uploaderId: 1, type: "LINK");
        var updateReq = new UpdateMaterialMetadataRequest("New Updated Title", "New Description", "https://newlink.com", [4, 5]);
        var command = new UpdateStudyMaterialMetadataCommand(1, 10, updateReq);

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Equal("New Updated Title", result.Title);
        Assert.Equal("New Description", result.Description);
        Assert.Equal("https://newlink.com", result.ExternalUrl);
        Assert.Equal(new long[] { 4, 5 }, result.SemanticTagIds);
        _repository.Verify(r => r.SaveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_metadata_by_non_uploader_throws_forbidden()
    {
        CreateSampleMaterial(10, uploaderId: 1); // Uploaded by student 1
        var updateReq = new UpdateMaterialMetadataRequest("Hacked Title", null, null, null);
        var command = new UpdateStudyMaterialMetadataCommand(2, 10, updateReq); // Attempted by student 2

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<StudyMaterial>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_external_url_on_file_material_throws_bad_request()
    {
        CreateSampleMaterial(10, uploaderId: 1, type: "FILE");
        var updateReq = new UpdateMaterialMetadataRequest("Title", null, "https://illegal-link.com", null);
        var command = new UpdateStudyMaterialMetadataCommand(1, 10, updateReq);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("BAD_REQUEST", ex.Code);
    }

    [Fact]
    public async Task Update_non_existent_or_deleted_material_throws_not_found()
    {
        CreateSampleMaterial(10, uploaderId: 1, deleted: true);
        var updateReq = new UpdateMaterialMetadataRequest("Title", null, null, null);
        var command = new UpdateStudyMaterialMetadataCommand(1, 10, updateReq);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    #endregion

    #region Delete Material Tests

    [Fact]
    public async Task Delete_material_sets_deleted_at_timestamp()
    {
        var existing = CreateSampleMaterial(10, uploaderId: 1);
        var command = new DeleteStudyMaterialCommand(1, 10);

        await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.NotNull(existing.DeletedAt);
        _repository.Verify(r => r.SaveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_material_by_non_uploader_throws_forbidden()
    {
        CreateSampleMaterial(10, uploaderId: 1);
        var command = new DeleteStudyMaterialCommand(2, 10);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
    }

    [Fact]
    public async Task Delete_already_deleted_material_throws_not_found()
    {
        CreateSampleMaterial(10, uploaderId: 1, deleted: true);
        var command = new DeleteStudyMaterialCommand(1, 10);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    #endregion

    #region Query Handlers Tests

    [Fact]
    public async Task Get_list_delegates_to_repository()
    {
        var expected = new StudyMaterialPage([], 0, 1, 20);
        var query = new GetStudyMaterialsListQuery(1);
        _repository.Setup(r => r.ListAsync(query, It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.Same(expected, result);
        _repository.Verify(r => r.ListAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Get_detail_returns_published_material()
    {
        CreateSampleMaterial(10, uploaderId: 1, status: "PUBLISHED");
        var query = new GetStudyMaterialDetailQuery(2, 10); // Viewed by other student

        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(10, result.StudyMaterialId);
    }

    [Fact]
    public async Task Get_detail_draft_by_non_author_throws_not_found()
    {
        CreateSampleMaterial(10, uploaderId: 1, status: "DRAFT");
        var query = new GetStudyMaterialDetailQuery(2, 10); // Viewed by other student

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Download_file_returns_stream_and_increments_counter()
    {
        CreateSampleMaterial(10, uploaderId: 1, type: "FILE");
        using var testStream = new MemoryStream(SamplePdfBytes);

        _storageService
            .Setup(s => s.ExistsAsync("202610/guid_lecture.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _storageService
            .Setup(s => s.OpenReadStreamAsync("202610/guid_lecture.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync(testStream);

        var query = new DownloadStudyMaterialQuery(2, 10);
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("lecture.pdf", result.FileName);
        Assert.Equal("application/pdf", result.ContentType);
        Assert.Same(testStream, result.FileStream);

        _repository.Verify(r => r.IncrementDownloadCountAsync(10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Download_link_material_throws_bad_request()
    {
        CreateSampleMaterial(10, uploaderId: 1, type: "LINK");
        var query = new DownloadStudyMaterialQuery(1, 10);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("BAD_REQUEST", ex.Code);
        _repository.Verify(r => r.IncrementDownloadCountAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Download_missing_physical_file_throws_not_found()
    {
        CreateSampleMaterial(10, uploaderId: 1, type: "FILE");
        _storageService
            .Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var query = new DownloadStudyMaterialQuery(1, 10);
        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Upload_multiple_files_without_course_saves_all_files_and_null_course_id()
    {
        using var stream1 = new MemoryStream(SamplePdfBytes);
        using var stream2 = new MemoryStream(Encoding.UTF8.GetBytes("Console.WriteLine(\"Hello\");"));
        var request = new UploadMaterialFileRequest(null, "General Study Pack", "Multi-file other material", [1]);
        var command = new UploadStudyMaterialFilesCommand(1, request, [
            new UploadMaterialFileItem(stream1, "slides.pdf", "application/pdf", stream1.Length),
            new UploadMaterialFileItem(stream2, "Program.cs", "text/plain", stream2.Length)
        ]);

        _storageService
            .Setup(s => s.SaveFileAsync(It.IsAny<Stream>(), "slides.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync(("202611/slides.pdf", stream1.Length));
        _storageService
            .Setup(s => s.SaveFileAsync(It.IsAny<Stream>(), "Program.cs", It.IsAny<CancellationToken>()))
            .ReturnsAsync(("202611/Program.cs", stream2.Length));

        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        Assert.Null(result.CourseId);
        Assert.Equal("slides.pdf", result.FileName);
        Assert.Equal(stream1.Length + stream2.Length, result.FileSizeBytes);
        Assert.NotNull(result.Files);
        Assert.Equal(2, result.Files!.Count);
        Assert.Equal("slides.pdf", result.Files[0].FileName);
        Assert.Equal("Program.cs", result.Files[1].FileName);
        _storageService.Verify(s => s.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _repository.Verify(r => r.SaveAsync(It.IsAny<StudyMaterial>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Download_specific_attached_file_returns_requested_file()
    {
        var material = CreateSampleMaterial(10, uploaderId: 1, type: "FILE");
        material.Files.Add(new StudyMaterialFile
        {
            StudyMaterialFileId = 101,
            StudyMaterialId = 10,
            FileName = "part1.pdf",
            StorageObjectKey = "202611/part1.pdf",
            MimeType = "application/pdf",
            FileSizeBytes = 500,
            DisplayOrder = 0
        });
        material.Files.Add(new StudyMaterialFile
        {
            StudyMaterialFileId = 102,
            StudyMaterialId = 10,
            FileName = "part2.txt",
            StorageObjectKey = "202611/part2.txt",
            MimeType = "text/plain",
            FileSizeBytes = 200,
            DisplayOrder = 1
        });

        using var expectedStream = new MemoryStream(Encoding.UTF8.GetBytes("part 2 content"));
        _storageService.Setup(s => s.ExistsAsync("202611/part2.txt", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _storageService.Setup(s => s.OpenReadStreamAsync("202611/part2.txt", It.IsAny<CancellationToken>())).ReturnsAsync(expectedStream);

        var result = await QueryHandlers.Handle(new DownloadStudyMaterialQuery(2, 10, 102), CancellationToken.None);

        Assert.Equal("part2.txt", result.FileName);
        Assert.Equal("text/plain", result.ContentType);
        Assert.Same(expectedStream, result.FileStream);
    }

    #endregion
}

