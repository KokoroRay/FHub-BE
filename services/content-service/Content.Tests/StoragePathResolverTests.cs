using Content.Infrastructure.Storage;
using Xunit;

namespace Content.Tests;

public sealed class StoragePathResolverTests
{
    [Theory]
    [InlineData("my photo.png", "my_photo.png")]
    [InlineData("tài liệu ôn tập #1?.pdf", "tài_liệu_ôn_tập_1.pdf")]
    [InlineData("../../../etc/passwd", "passwd")]
    [InlineData("..\\windows\\system32\\cmd.exe", "cmd.exe")]
    [InlineData("normal_file.docx", "normal_file.docx")]
    [InlineData("special!@#$%^&*()_+={}|[]:;\"'<>,?.zip", "special.zip")]
    public void SanitizeFileName_cleans_dangerous_and_url_breaking_characters(string input, string expectedEnding)
    {
        var sanitized = StoragePathResolver.SanitizeFileName(input);
        Assert.False(sanitized.Contains('/') || sanitized.Contains('\\'));
        Assert.False(sanitized.Contains(' '));
        Assert.False(sanitized.Contains('#') || sanitized.Contains('?'));
        Assert.EndsWith(expectedEnding, sanitized);
    }

    [Theory]
    [InlineData("avatar", "101", "my_pic.jpg", "avatars/101/avatar_")]
    [InlineData("materials", "CS101", "syllabus.pdf", "materials/CS101/")]
    [InlineData("questions", "200", "screenshot.png", "questions/200/")]
    [InlineData("answers", "300", "diagram.webp", "answers/300/")]
    [InlineData("articles", "tech", "cover.png", "articles/tech/")]
    public void GenerateStorageKey_creates_predictable_and_partitioned_paths(
        string resourceType, string scopeId, string fileName, string expectedPrefix)
    {
        var key = StoragePathResolver.GenerateStorageKey(resourceType, fileName, scopeId);

        Assert.StartsWith(expectedPrefix, key);
        Assert.False(key.Contains('\\'));
        Assert.DoesNotContain(" ", key);
        Assert.DoesNotContain("..", key);
        Assert.EndsWith(Path.GetExtension(fileName), key);
    }

    [Theory]
    [InlineData("test.png", null, "image/png")]
    [InlineData("test.jpg", null, "image/jpeg")]
    [InlineData("test.webp", null, "image/webp")]
    [InlineData("test.pdf", null, "application/pdf")]
    [InlineData("test.docx", null, "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("test.unknown", null, "application/octet-stream")]
    [InlineData("test.png", "image/png", "image/png")]
    public void ResolveContentType_detects_correct_mime_type(string fileName, string? provided, string expectedMime)
    {
        var mime = StoragePathResolver.ResolveContentType(fileName, provided);
        Assert.Equal(expectedMime, mime);
    }

    [Theory]
    [InlineData("questions/1/2026/11/img.png", "questions/1/2026/11/img.png")]
    [InlineData("/api/content/media/articles/5/2026/11/img.png", "articles/5/2026/11/img.png")]
    [InlineData("https://cdn.fhub.com.vn/questions/10/2026/11/img.jpg", "questions/10/2026/11/img.jpg")]
    [InlineData("https://api.fhub.com.vn/api/content/media/avatars/1/avatar.png", "avatars/1/avatar.png")]
    [InlineData("../../../etc/passwd", null)]
    public void ExtractStorageKey_resolves_clean_keys(string input, string? expected)
    {
        var key = StoragePathResolver.ExtractStorageKey(input);
        Assert.Equal(expected, key);
    }

    [Fact]
    public void ExtractStorageKeysFromMarkdown_finds_all_image_keys()
    {
        var markdown = @"
Đây là nội dung câu hỏi:
![Ảnh 1](https://cdn.fhub.com.vn/questions/1/2026/11/a.png)
Một đoạn văn bản khác.
![Ảnh 2](/api/content/media/questions/1/2026/11/b.png)
";
        var keys = StoragePathResolver.ExtractStorageKeysFromMarkdown(markdown);
        Assert.Equal(2, keys.Count);
        Assert.Contains("questions/1/2026/11/a.png", keys);
        Assert.Contains("questions/1/2026/11/b.png", keys);
    }
}
