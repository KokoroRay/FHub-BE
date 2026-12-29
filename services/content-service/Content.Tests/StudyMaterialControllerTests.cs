using System.Security.Claims;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Commands.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class StudyMaterialControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    private StudyMaterialsController CreateController(string? sub = "1", string role = "Student")
    {
        var controller = new StudyMaterialsController(_mediator.Object);
        var claims = new List<Claim>();
        if (sub != null) claims.Add(new Claim("sub", sub));
        if (role != null) claims.Add(new Claim(ClaimTypes.Role, role));

        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
        return controller;
    }

    private static StudyMaterialDto SampleDto => new(
        StudyMaterialId: 10,
        UploaderUserId: 1,
        CourseId: 100,
        Title: "Sample Title",
        Description: "Sample Description",
        MaterialType: "FILE",
        FileName: "test.pdf",
        FileSizeBytes: 1024,
        MimeType: "application/pdf",
        ExternalUrl: null,
        IsPinned: false,
        Status: "PUBLISHED",
        DownloadCount: 0,
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: DateTime.UtcNow,
        SemanticTagIds: [1, 2]);

    [Fact]
    public async Task Upload_returns_created_at_action()
    {
        var controller = CreateController();
        var fileMock = new Mock<IFormFile>();
        var content = "%PDF-1.4 sample content"u8.ToArray();
        fileMock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(content));
        fileMock.Setup(f => f.Length).Returns(content.Length);
        fileMock.Setup(f => f.FileName).Returns("test.pdf");
        fileMock.Setup(f => f.ContentType).Returns("application/pdf");

        _mediator
            .Setup(m => m.Send(It.IsAny<UploadStudyMaterialFileCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto);

        var actionResult = await controller.Upload(fileMock.Object, 100, "Sample Title", null, [1, 2]);

        var createdAt = Assert.IsType<CreatedAtActionResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialDto>>(createdAt.Value);
        Assert.True(response.Success);
        Assert.Equal(10, response.Data!.StudyMaterialId);
    }

    [Fact]
    public async Task Upload_null_or_empty_file_throws_validation_error()
    {
        var controller = CreateController();
        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            controller.Upload(null, 100, "Sample Title"));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task List_returns_ok_with_page()
    {
        var controller = CreateController();
        var page = new StudyMaterialPage([new StudyMaterialListItemDto(
            10, 1, 100, "Sample Title", null, "FILE", "test.pdf", 1024, "application/pdf", null, false, "PUBLISHED", 0, DateTime.UtcNow, DateTime.UtcNow, [1])],
            TotalCount: 1, PageNumber: 1, PageSize: 20);

        _mediator
            .Setup(m => m.Send(It.IsAny<GetStudyMaterialsListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);

        var actionResult = await controller.List();

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialPage>>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data!.TotalCount);
    }

    [Fact]
    public async Task Get_detail_returns_ok_with_dto()
    {
        var controller = CreateController();
        _mediator
            .Setup(m => m.Send(It.IsAny<GetStudyMaterialDetailQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto);

        var actionResult = await controller.Get(10, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialDto>>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal(10, response.Data!.StudyMaterialId);
    }

    [Fact]
    public async Task Add_link_returns_created_at_action()
    {
        var controller = CreateController();
        var linkDto = SampleDto with { MaterialType = "LINK", ExternalUrl = "https://example.com" };
        _mediator
            .Setup(m => m.Send(It.IsAny<AddStudyMaterialLinkCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(linkDto);

        var actionResult = await controller.AddLink(new AddMaterialLinkRequest(100, "Link Title", "https://example.com"), CancellationToken.None);

        var createdAt = Assert.IsType<CreatedAtActionResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialDto>>(createdAt.Value);
        Assert.True(response.Success);
        Assert.Equal("LINK", response.Data!.MaterialType);
    }

    [Fact]
    public async Task Update_returns_ok_with_updated_dto()
    {
        var controller = CreateController();
        _mediator
            .Setup(m => m.Send(It.IsAny<UpdateStudyMaterialMetadataCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto with { Title = "Updated" });

        var actionResult = await controller.Update(10, new UpdateMaterialMetadataRequest("Updated"), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialDto>>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal("Updated", response.Data!.Title);
    }

    [Fact]
    public async Task Delete_returns_ok()
    {
        var controller = CreateController();
        var actionResult = await controller.Delete(10, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsType<ApiResponse<object>>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal("Study material deleted.", response.Message);
        _mediator.Verify(m => m.Send(It.IsAny<DeleteStudyMaterialCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Download_returns_file_result()
    {
        var controller = CreateController();
        var stream = new MemoryStream("%PDF-1.4 fake"u8.ToArray());
        var downloadResult = new StudyMaterialDownloadResult(stream, "application/pdf", "lecture.pdf");

        _mediator
            .Setup(m => m.Send(It.IsAny<DownloadStudyMaterialQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(downloadResult);

        var actionResult = await controller.Download(10, CancellationToken.None);

        var fileResult = Assert.IsType<FileStreamResult>(actionResult);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("lecture.pdf", fileResult.FileDownloadName);
    }

    [Fact]
    public async Task Controller_throws_unauthorized_if_sub_claim_is_missing()
    {
        var controller = CreateController(sub: null);
        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() => controller.Delete(10, CancellationToken.None));
        Assert.Equal("UNAUTHORIZED", ex.Code);
    }

    [Fact]
    public async Task Upload_multiple_files_with_null_course_sends_multi_file_command()
    {
        var controller = CreateController();
        var file1 = new Mock<IFormFile>();
        var pdfBytes = "%PDF-1.4 sample"u8.ToArray();
        file1.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(pdfBytes));
        file1.Setup(f => f.Length).Returns(pdfBytes.Length);
        file1.Setup(f => f.FileName).Returns("a.pdf");
        file1.Setup(f => f.ContentType).Returns("application/pdf");

        var file2 = new Mock<IFormFile>();
        var txtBytes = "hello"u8.ToArray();
        file2.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(txtBytes));
        file2.Setup(f => f.Length).Returns(txtBytes.Length);
        file2.Setup(f => f.FileName).Returns("notes.txt");
        file2.Setup(f => f.ContentType).Returns("text/plain");

        var expectedDto = SampleDto with { CourseId = null };
        _mediator
            .Setup(m => m.Send(It.Is<UploadStudyMaterialFilesCommand>(c => c.Request.CourseId == null && c.Files.Count == 2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        var actionResult = await controller.Upload(
            file: null,
            courseId: null,
            title: "Multi File Pack",
            files: [file1.Object, file2.Object]);

        var createdAt = Assert.IsType<CreatedAtActionResult>(actionResult);
        var response = Assert.IsType<ApiResponse<StudyMaterialDto>>(createdAt.Value);
        Assert.True(response.Success);
        Assert.Null(response.Data!.CourseId);
    }
}

