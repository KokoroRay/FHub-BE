using System.Net;
using System.Security.Claims;
using System.Text;
using Content.API.Controllers;
using Content.Application.DTOs.Articles;
using Content.Application.Interfaces;
using Content.Infrastructure.Moderation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class OpenAiImageModerationTests
{
    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handler(request));
    }

    [Fact]
    public async Task ModerateImageAsync_returns_flagged_when_openai_flags_sexual_content()
    {
        var json = """
        {
          "id": "modr-test-1",
          "model": "omni-moderation-latest",
          "results": [
            {
              "flagged": true,
              "categories": {
                "sexual": true,
                "violence": false
              }
            }
          ]
        }
        """;

        string? capturedAuth = null;
        string? capturedBody = null;
        var handler = new StubHttpMessageHandler(req =>
        {
            capturedAuth = req.Headers.Authorization?.ToString();
            capturedBody = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OPENAI_API_KEY"] = "test-placeholder-key" })
            .Build();

        var svc = new OpenAiModerationService(
            new HttpClient(handler),
            cfg,
            NullLogger<OpenAiModerationService>.Instance);

        var pngHeader = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };
        var result = await svc.ModerateImageAsync(pngHeader, "image/png", "sample.png");

        Assert.True(result.IsFlagged);
        Assert.Equal("sexual", result.ViolationCategory);
        Assert.Equal("OpenAI:omni-moderation-latest", result.Provider);
        Assert.Equal("Bearer test-placeholder-key", capturedAuth);
        Assert.Contains("omni-moderation-latest", capturedBody);
        Assert.Contains("data:image/png;base64,", capturedBody);
    }

    [Fact]
    public async Task ModerateImageAsync_returns_clean_when_openai_does_not_flag()
    {
        var json = """{"results":[{"flagged":false,"categories":{"sexual":false}}]}""";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OPENAI_API_KEY"] = "test-placeholder-key" })
            .Build();

        var svc = new OpenAiModerationService(
            new HttpClient(handler),
            cfg,
            NullLogger<OpenAiModerationService>.Instance);

        var result = await svc.ModerateImageAsync(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg", "clean.jpg");

        Assert.False(result.IsFlagged);
        Assert.Equal("OpenAI:omni-moderation-latest", result.Provider);
    }

    [Fact]
    public async Task ModerateImageAsync_falls_back_to_heuristic_when_api_key_missing()
    {
        var cfg = new ConfigurationBuilder().Build();
        var svc = new OpenAiModerationService(
            new HttpClient(new StubHttpMessageHandler(_ => throw new InvalidOperationException("Should not call HTTP"))),
            cfg,
            NullLogger<OpenAiModerationService>.Instance);

        var result = await svc.ModerateImageAsync(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, "image/png", "safe.png");

        Assert.False(result.IsFlagged);
        Assert.Equal("HeuristicFallback", result.Provider);
    }

    [Fact]
    public async Task MediaController_rejects_image_when_ai_moderation_flags_violation()
    {
        var storage = new Mock<IFileStorageService>();
        var moderation = new Mock<IImageModerationService>();
        moderation
            .Setup(m => m.ModerateImageAsync(It.IsAny<byte[]>(), "image/png", "flagged.png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageModerationResult(true, "violence", "Vi phạm bạo lực", "OpenAI:omni-moderation-latest"));

        var controller = new MediaController(storage.Object, moderation.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "TestAuth"))
                }
            }
        };

        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02 };
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("flagged.png");
        fileMock.Setup(f => f.Length).Returns(pngBytes.Length);
        fileMock.Setup(f => f.ContentType).Returns("image/png");
        fileMock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(pngBytes));

        var action = await controller.Upload(fileMock.Object, "articles", null, CancellationToken.None);

        var badReq = Assert.IsType<BadRequestObjectResult>(action);
        var envelope = Assert.IsType<ApiResponse<object>>(badReq.Value);
        Assert.False(envelope.Success);
        Assert.Equal("CONTENT_VIOLATION_SEVERE", envelope.Code);
        storage.Verify(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AnalyzeContentAsync_returns_auto_reject_when_openai_flags_severe_text()
    {
        var json = """
        {
          "results": [
            {
              "flagged": true,
              "categories": { "harassment": true },
              "category_scores": { "harassment": 0.91 }
            }
          ]
        }
        """;
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OPENAI_API_KEY"] = "test-key" })
            .Build();
        var svc = new OpenAiModerationService(new HttpClient(handler), cfg, NullLogger<OpenAiModerationService>.Instance);

        var result = await svc.AnalyzeContentAsync("Title", "Abusive text");

        Assert.True(result.IsViolation);
        Assert.Equal("SEVERE", result.Severity);
        Assert.Equal("AUTO_REJECT", result.Action);
        Assert.Contains("harassment", result.Categories);
    }

    [Fact]
    public async Task AnalyzeContentAsync_returns_clean_when_openai_does_not_flag_text()
    {
        var json = """{"results":[{"flagged":false,"categories":{"harassment":false},"category_scores":{"harassment":0.02}}]}""";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OPENAI_API_KEY"] = "test-key" })
            .Build();
        var svc = new OpenAiModerationService(new HttpClient(handler), cfg, NullLogger<OpenAiModerationService>.Instance);

        var result = await svc.AnalyzeContentAsync("Algorithms", "QuickSort lecture notes");

        Assert.False(result.IsViolation);
        Assert.Equal("CLEAN", result.Severity);
        Assert.Equal("APPROVE", result.Action);
    }
}
