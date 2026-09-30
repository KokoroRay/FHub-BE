using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Application.Validators.Articles;
using Content.Infrastructure.Security;

namespace Content.Tests;

public sealed class ArticleValidationTests
{
    private static ArticleRequest Valid => new("Title", "<p>Content</p>");
    public static IEnumerable<object[]> InvalidRequests()
    {
        yield return [Valid with { Title = " " }];
        yield return [Valid with { Title = new string('a', 301) }];
        yield return [Valid with { Title = "x\0y" }];
        yield return [Valid with { Content = null! }];
        yield return [Valid with { Content = new string('界', 100_000) }];
        yield return [Valid with { Content = "x\0y" }];
        yield return [Valid with { Summary = new string('a', 1001) }];
        yield return [Valid with { CoverImageUrl = "javascript:alert(1)" }];
        yield return [Valid with { CoverImageUrl = "https://user:pass@host/a" }];
        yield return [Valid with { Status = "HIDDEN" }];
        yield return [Valid with { Status = null! }];
        yield return [Valid with { SemanticTagIds = [1, 1] }];
        yield return [Valid with { SemanticTagIds = [0] }];
        yield return [Valid with { SemanticTagIds = Enumerable.Range(1, 11).Select(i => (long)i).ToArray() }];
    }
    [Theory, MemberData(nameof(InvalidRequests))]
    public void Invalid_payload_is_rejected_for_create_and_update(ArticleRequest request)
    {
        Assert.False(new CreateArticleValidator().Validate(new CreateArticleCommand(1, request)).IsValid);
        Assert.False(new UpdateArticleValidator().Validate(new UpdateArticleCommand(1, 2, 3, request)).IsValid);
    }
    [Fact]
    public void Boundary_payload_is_valid()
    {
        Assert.True(new ArticleRequestValidator().Validate(Valid with { Title = new string('a', 300), Summary = new string('b', 1000),
            Content = new string('a', 256_000), CoverImageUrl = "https://example.org/image.png", SemanticTagIds = [1, 2] }).IsValid);
    }
    [Theory]
    [InlineData(0, 20, false, null)]
    [InlineData(1, 101, false, null)]
    [InlineData(100001, 20, false, null)]
    [InlineData(1, 20, false, "DRAFT")]
    [InlineData(1, 20, true, "HIDDEN")]
    public void Invalid_list_filter_is_rejected(int page, int size, bool mine, string? status)
        => Assert.False(new GetArticlesValidator().Validate(new GetArticlesQuery(1, Mine: mine, Status: status, PageNumber: page, PageSize: size)).IsValid);
    [Fact]
    public void Ids_and_null_payload_are_validated()
    {
        Assert.False(new GetArticleValidator().Validate(new GetArticleQuery(1, -1)).IsValid);
        Assert.False(new DeleteArticleValidator().Validate(new DeleteArticleCommand(1, 1, 0)).IsValid);
        Assert.False(new CreateArticleValidator().Validate(new CreateArticleCommand(0, Valid)).IsValid);
        Assert.False(new CreateArticleValidator().Validate(new CreateArticleCommand(1, null!)).IsValid);
        Assert.False(new GetArticlesValidator().Validate(new GetArticlesQuery(1, AuthorUserId: 2, Mine: true)).IsValid);
    }
    [Theory]
    [InlineData("<p onclick='x()'>safe<script>alert(1)</script></p>")]
    [InlineData("<svg onload='x()'><script>x()</script></svg><p>safe</p>")]
    [InlineData("<a href='jav&#x61;script:alert(1)'>safe</a>")]
    [InlineData("<img src='data:text/html,bad' onerror='x()'><p>safe</p>")]
    [InlineData("<iframe src='https://evil.org'></iframe><p style='background:url(javascript:x())'>safe</p>")]
    public void Sanitizer_removes_active_content(string html)
    {
        var result = new RichTextSanitizer().Sanitize(html);
        foreach (var forbidden in new[] { "<script", "<svg", "<iframe", "onclick", "onerror", "javascript:", "data:", "style=" })
            Assert.DoesNotContain(forbidden, result, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("safe", result);
    }
    [Theory]
    [InlineData("//evil.org/x")]
    [InlineData("/relative")]
    [InlineData("https://user:pass@host/a")]
    public void Sanitizer_disallows_relative_or_credential_urls(string url)
        => Assert.DoesNotContain("src=", new RichTextSanitizer().Sanitize($"<img src='{url}'>"));
    [Fact]
    public void Sanitizer_preserves_supported_rich_text()
    {
        const string html = "<h2>Title</h2><p><strong>Bold</strong></p><pre><code>x &lt; 2</code></pre><ul><li>A</li></ul><img src=\"https://example.org/a.png\">";
        var sanitizer = new RichTextSanitizer();
        Assert.Equal(html, sanitizer.Sanitize(html));
        Assert.True(sanitizer.HasContent(sanitizer.Sanitize(html)));
    }
}
