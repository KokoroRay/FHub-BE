using System.Net;
using System.Text.Json;
using Identity.Domain.Exceptions;
using Identity.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Identity.Tests.Security;

public sealed class ExternalSecurityServicesTests
{
    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }

    private static IConfiguration Config(params (string Key, string? Value)[] entries) => new ConfigurationBuilder()
        .AddInMemoryCollection(entries.ToDictionary(x => x.Key, x => x.Value)).Build();

    [Theory]
    [InlineData("Development", "dev_google_student@fpt.edu.vn", "student@fpt.edu.vn")]
    [InlineData("Testing", "test_google_no-email", "student.fpt@fpt.edu.vn")]
    [InlineData("Local", "DEV_GOOGLE_teacher@fpt.edu.vn", "teacher@fpt.edu.vn")]
    public async Task Development_tokens_are_scoped_to_development_environments(string environment, string token, string expectedEmail)
    {
        using var client = new HttpClient(new StubHttpHandler(_ => throw new InvalidOperationException("HTTP must not be called")));
        var validator = new GoogleTokenValidator(client, Config(("ASPNETCORE_ENVIRONMENT", environment)), NullLogger<GoogleTokenValidator>.Instance);
        var result = await validator.ValidateAsync(token);
        Assert.Equal(expectedEmail, result.Email);
        Assert.True(result.EmailVerified);
        Assert.StartsWith("google-dev-sub-", result.Subject);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_google_token_is_rejected(string? token)
    {
        using var client = new HttpClient(new StubHttpHandler(_ => throw new InvalidOperationException()));
        await Assert.ThrowsAsync<IdentityValidationException>(() => new GoogleTokenValidator(client, Config(), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync(token!));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("\"true\"", true)]
    [InlineData("false", false)]
    [InlineData("\"false\"", false)]
    [InlineData("123", false)]
    [InlineData("null", false)]
    public async Task Production_google_response_maps_verification_and_profile(string verified, bool expected)
    {
        using var client = new HttpClient(new StubHttpHandler(request =>
        {
            Assert.Equal("oauth2.googleapis.com", request.RequestUri!.Host);
            Assert.Contains("id_token=dev_google_a%2Bb%26c", request.RequestUri.Query);
            return new(HttpStatusCode.OK) { Content = new StringContent($$"""{"sub":"google-id","email":"user@fpt.edu.vn","email_verified":{{verified}},"name":"Student","hd":"fpt.edu.vn","aud":"expected"}""") };
        }));
        var result = await new GoogleTokenValidator(client, Config(("ASPNETCORE_ENVIRONMENT", "Production"), ("GOOGLE_CLIENT_ID", "expected")), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync(" dev_google_a+b&c ");
        Assert.Equal("google-id", result.Subject); Assert.Equal("user@fpt.edu.vn", result.Email);
        Assert.Equal(expected, result.EmailVerified); Assert.Equal("Student", result.Name); Assert.Equal("fpt.edu.vn", result.HostedDomain);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"sub\":\" \"}")]
    [InlineData("{\"sub\":\"id\"}")]
    [InlineData("{\"sub\":\"id\",\"email\":\" \"}")]
    public async Task Missing_required_claims_are_rejected(string json)
    {
        using var client = new HttpClient(new StubHttpHandler(_ => new(HttpStatusCode.OK) { Content = new StringContent(json) }));
        await Assert.ThrowsAsync<UnauthorizedException>(() => new GoogleTokenValidator(client, Config(("ASPNETCORE_ENVIRONMENT", "Production")), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync("real-token"));
    }

    [Theory]
    [InlineData("{}", null)]
    [InlineData("{\"aud\":\"expected\"}", "expected")]
    [InlineData("{\"aud\":\"different\"}", "expected")]
    public async Task Optional_claims_and_client_id_configuration_are_supported(string extra, string? expectedClient)
    {
        var claims = JsonSerializer.Deserialize<Dictionary<string, object>>(extra)!;
        claims["sub"] = "id"; claims["email"] = "user@test.local";
        using var client = new HttpClient(new StubHttpHandler(_ => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(claims)) }));
        var result = await new GoogleTokenValidator(client, Config(("ASPNETCORE_ENVIRONMENT", "Production"), ("Authentication:Google:ClientId", expectedClient)), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync("token");
        Assert.False(result.EmailVerified); Assert.Null(result.Name); Assert.Null(result.HostedDomain);
    }

    [Fact]
    public async Task Google_rejection_and_network_failure_have_distinct_errors()
    {
        using var rejected = new HttpClient(new StubHttpHandler(_ => new(HttpStatusCode.BadRequest) { Content = new StringContent("invalid_token") }));
        await Assert.ThrowsAsync<UnauthorizedException>(() => new GoogleTokenValidator(rejected, Config(), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync("real-token"));
        using var unavailable = new HttpClient(new StubHttpHandler(_ => throw new HttpRequestException("offline")));
        var error = await Assert.ThrowsAsync<IdentityException>(() => new GoogleTokenValidator(unavailable, Config(), NullLogger<GoogleTokenValidator>.Instance).ValidateAsync("real-token"));
        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    [Theory]
    [InlineData("", "user", "password", "invalid")]
    [InlineData("localhost", "", "password", "0")]
    [InlineData("localhost", "user", "", "2525")]
    public async Task Missing_smtp_settings_skip_delivery_and_log_warning(string host, string user, string password, string port)
    {
        var logger = new Mock<ILogger<SmtpEmailService>>();
        var service = new SmtpEmailService(Config(("SMTP_HOST", host), ("SMTP_USER", user), ("SMTP_PASSWORD", password), ("SMTP_PORT", port)), logger.Object);
        await service.SendPasswordResetEmailAsync("user@test.local", "reset");
        await service.SendTwoFactorOtpEmailAsync("user@test.local", "123456");
        logger.Verify(x => x.Log(LogLevel.Warning, It.IsAny<EventId>(), It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("credentials missing")), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Invalid_sender_is_logged_without_attempting_network_or_breaking_request()
    {
        var logger = new Mock<ILogger<SmtpEmailService>>();
        var service = new SmtpEmailService(Config(("Smtp:Host", "localhost"), ("Smtp:User", "test"), ("Smtp:Password", "test"), ("Smtp:FromEmail", "invalid-address"), ("Smtp:FromName", "Tests"), ("Smtp:Port", "2525")), logger.Object);
        await service.SendPasswordResetEmailAsync("user@test.local", "reset");
        logger.Verify(x => x.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.Is<Exception?>(e => e is FormatException), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }
}
