using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Content.Application.DTOs.Articles;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace Content.Tests;

public sealed class ArticleApiTests
{
    private sealed class Factory : WebApplicationFactory<Program>
    {
        public const string Key = "test-only-signing-key-with-at-least-64-bytes-for-fhub-security-2026";
        public Mock<IArticleRepository> Repository { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Key", Key);
            builder.UseSetting("Jwt:Issuer", "test");
            builder.UseSetting("Jwt:Audience", "test");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IArticleRepository>();
                services.AddSingleton(Repository.Object);
            });
        }
        public HttpClient Client(string? role = "Student", string subject = "1", bool expired = false, string? key = null, string audience = "test")
        {
            var client = CreateClient();
            if (role is not null)
            {
                var token = new JwtSecurityToken("test", audience, [new Claim("sub", subject), new Claim("role", role)],
                    DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddMinutes(expired ? -10 : 10),
                    new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? Key)), SecurityAlgorithms.HmacSha256));
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
            }
            return client;
        }
    }
    [Theory]
    [InlineData(null, "1", false, 401)]
    [InlineData("Admin", "1", false, 403)]
    [InlineData("Student", "invalid", false, 401)]
    [InlineData("Student", "0", false, 401)]
    [InlineData("Student", "1", true, 401)]
    public async Task Authentication_and_role_are_enforced(string? role, string subject, bool expired, int expected)
    {
        await using var factory = new Factory();
        using var client = factory.Client(role, subject, expired);
        var result = await client.PostAsJsonAsync("/api/content/articles", new ArticleRequest("Title", "Body"));
        Assert.Equal(expected, (int)result.StatusCode);
        Assert.False((await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("success").GetBoolean());
    }
    [Fact]
    public async Task Wrong_signature_and_audience_are_rejected()
    {
        await using var factory = new Factory();
        using var badKey = factory.Client(key: "wrong-signing-key-with-at-least-32-bytes");
        using var badAudience = factory.Client(audience: "other");
        Assert.Equal(HttpStatusCode.Unauthorized, (await badKey.PostAsJsonAsync("/api/content/articles", new ArticleRequest("Title", "Body"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await badAudience.PostAsJsonAsync("/api/content/articles", new ArticleRequest("Title", "Body"))).StatusCode);
    }
    [Theory]
    [InlineData(null, 428)]
    [InlineData("7", 400)]
    [InlineData("*", 400)]
    [InlineData("W/\"7\"", 400)]
    [InlineData("\"7\", \"8\"", 400)]
    public async Task Mutations_require_one_strong_etag(string? etag, int expected)
    {
        await using var factory = new Factory();
        using var client = factory.Client();
        if (etag is not null) client.DefaultRequestHeaders.TryAddWithoutValidation("If-Match", etag);
        Assert.Equal(expected, (int)(await client.DeleteAsync("/api/content/articles/10")).StatusCode);
        Assert.Equal(expected, (int)(await client.PutAsJsonAsync("/api/content/articles/10", new ArticleRequest("Title", "Body"))).StatusCode);
    }
    [Fact]
    public async Task Crud_routes_use_jwt_author_and_return_etag_and_location()
    {
        await using var factory = new Factory();
        Article? saved = null;
        factory.Repository.Setup(r => r.Add(It.IsAny<Article>())).Callback<Article>(a => { a.ArticleId = 10; a.Version = 7; saved = a; });
        factory.Repository.Setup(r => r.FindAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(() => saved);
        using var client = factory.Client();
        var create = await client.PostAsJsonAsync("/api/content/articles", new { title = "Title", content = "<p>Body</p>", authorUserId = 999, semanticTagIds = new long[] { 2, 3 } });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.EndsWith("/api/content/articles/10", create.Headers.Location!.ToString());
        Assert.Equal("\"7\"", create.Headers.ETag!.Tag);
        Assert.Equal(1, saved!.AuthorUserId);
        Assert.Equal(new long[] { 2, 3 }, saved.ContentTags.Select(t => t.SemanticTagId).Order().ToArray());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(create.Headers.Location)).StatusCode);
        client.DefaultRequestHeaders.TryAddWithoutValidation("If-Match", "\"7\"");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/content/articles/10", new ArticleRequest("Updated", "<p>New</p>", Status: "PUBLISHED"))).StatusCode);
        Assert.Equal("Updated", saved.Title);
        Assert.Empty(saved.ContentTags);
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/content/articles/10")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/content/articles/10")).StatusCode);
    }
    [Fact]
    public async Task Validation_and_internal_errors_use_safe_envelope()
    {
        await using var factory = new Factory();
        using var client = factory.Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/content/articles", new ArticleRequest(" ", "body"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/content/articles?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/content/articles?pageNumber=abc")).StatusCode);
        factory.Repository.Setup(r => r.FindAsync(10, It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("SECRET_DB_PASSWORD"));
        var response = await client.GetAsync("/api/content/articles/10");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("SECRET_DB_PASSWORD", body);
        Assert.Contains("traceId", body);
    }
    [Theory]
    [InlineData("VERSION_CONFLICT", 412)]
    [InlineData("ARTICLE_LOCKED", 409)]
    [InlineData("FORBIDDEN", 403)]
    public async Task Business_errors_map_to_http_status(string code, int expected)
    {
        await using var factory = new Factory();
        factory.Repository.Setup(r => r.FindAsync(10, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Content.Domain.Exceptions.ArticleException(code, "Business error."));
        using var client = factory.Client();
        var response = await client.GetAsync("/api/content/articles/10");
        Assert.Equal(expected, (int)response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
    [Fact]
    public async Task Database_concurrency_error_maps_to_precondition_failed()
    {
        await using var factory = new Factory();
        factory.Repository.Setup(r => r.FindAsync(10, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException());
        using var client = factory.Client();
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await client.GetAsync("/api/content/articles/10")).StatusCode);
    }
}
