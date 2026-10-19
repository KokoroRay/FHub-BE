using System.Security.Claims;
using System.Text;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class MediaControllerTests
{
    private readonly Mock<IFileStorageService> _storageService = new();

    private MediaController CreateController(string? sub = "1", string role = "Student")
    {
        var controller = new MediaController(_storageService.Object);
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

    [Fact]
    public async Task Upload_valid_question_image_succeeds()
    {
        var controller = CreateController("100");
        var fileMock = new Mock<IFormFile>();
        var content = "Fake image content"u8.ToArray();
        var ms = new MemoryStream(content);

        fileMock.Setup(f => f.FileName).Returns("question_screenshot.png");
        fileMock.Setup(f => f.Length).Returns(content.Length);
        fileMock.Setup(f => f.ContentType).Returns("image/png");
        fileMock.Setup(f => f.OpenReadStream()).Returns(ms);

        var uploadResult = new StorageUploadResult(
            "questions/100/2026/10/img_123.png",
            "https://cdn.fhub.com.vn/questions/100/2026/10/img_123.png",
            content.Length,
            "image/png",
            "img_123.png");

        _storageService
            .Setup(s => s.UploadAsync(It.IsAny<Stream>(), "question_screenshot.png", "questions", "100", "image/png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(uploadResult);

        var actionResult = await controller.Upload(fileMock.Object, "questions", null, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ApiResponse<StorageUploadResult>>(okResult.Value);
        Assert.True(envelope.Success);
        Assert.Equal("https://cdn.fhub.com.vn/questions/100/2026/10/img_123.png", envelope.Data?.PublicUrl);
    }

    [Fact]
    public async Task Upload_disallowed_extension_for_avatar_throws_validation_error()
    {
        var controller = CreateController("100");
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("malicious_script.exe");
        fileMock.Setup(f => f.Length).Returns(100);

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            controller.Upload(fileMock.Object, "avatars", null, CancellationToken.None));

        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Upload_oversized_image_throws_file_too_large()
    {
        var controller = CreateController("100");
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("large.png");
        fileMock.Setup(f => f.Length).Returns(15 * 1024 * 1024); // 15 MB > 10 MB limit

        var ex = await Assert.ThrowsAsync<StudyMaterialException>(() =>
            controller.Upload(fileMock.Object, "questions", null, CancellationToken.None));

        Assert.Equal("FILE_TOO_LARGE", ex.Code);
    }

    [Fact]
    public async Task Get_returns_file_stream_when_exists()
    {
        var controller = CreateController("100");
        var storageKey = "questions/100/2026/10/img_123.png";
        var content = "image stream data"u8.ToArray();
        Stream stream = new MemoryStream(content);

        _storageService.Setup(s => s.ExistsAsync(storageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _storageService.Setup(s => s.OpenReadStreamAsync(storageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stream);

        var result = await controller.Get(storageKey, CancellationToken.None);

        var fileResult = Assert.IsType<FileStreamResult>(result);
        Assert.Equal("image/png", fileResult.ContentType);
        Assert.Equal("img_123.png", fileResult.FileDownloadName);
    }
}
