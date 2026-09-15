using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Xunit;
using Governance.Application.DTOs;
using Governance.Application.DTOs.External;
using Governance.Application.DTOs.UserManagement;
using Governance.Infrastructure.Clients;

namespace Governance.UnitTests.Infrastructure;

public class ClientTests
{
    private readonly Mock<ILogger<IdentityServiceClient>> _identityLoggerMock = new();
    private readonly Mock<ILogger<ProfileServiceClient>> _profileLoggerMock = new();

    [Fact]
    public async Task IdentityServiceClient_GetUsersAsync_WhenHttpSucceeds_ShouldReturnResponse()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var sampleData = new PagedResult<IdentityUserDto>(
            new[] { new IdentityUserDto { UserId = 1, Email = "test@fpt.edu.vn", FullName = "Test User" } },
            1, 1, 10);

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = JsonContent.Create(sampleData)
            });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        var query = new UserFilterQuery { PageNumber = 1, PageSize = 10, Keyword = "test", Status = "Active" };

        // Act
        var result = await service.GetUsersAsync(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.Items[0].UserId.Should().Be(1);
    }

    [Fact]
    public async Task IdentityServiceClient_GetUsersAsync_WhenHttpFails_ShouldReturnFallback()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        var query = new UserFilterQuery { PageNumber = 1, PageSize = 10, Keyword = "admin", Status = "Active" };

        // Act
        var result = await service.GetUsersAsync(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task IdentityServiceClient_GetUserByIdAsync_WhenHttpSucceeds_ShouldReturnUser()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var user = new IdentityUserDto { UserId = 5, Email = "user5@fpt.edu.vn", FullName = "User Five" };

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/api/staff/accounts/5")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = JsonContent.Create(user)
            });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.GetUserByIdAsync(5, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(5);
    }

    [Fact]
    public async Task IdentityServiceClient_GetUserByIdAsync_WhenHttpFails_ShouldReturnFallback()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.NotFound });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.GetUserByIdAsync(5, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(5);
    }

    [Fact]
    public async Task IdentityServiceClient_GetUserByIdAsync_WhenInvalidId_ShouldReturnNullFallback()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Error"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.GetUserByIdAsync(-1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task IdentityServiceClient_UpdateUserStatusAsync_ShouldSendPutRequest()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.UpdateUserStatusAsync(10, "Suspended", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_UpdateUserStatusAsync_WhenException_ShouldReturnTrueGracefully()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network down"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.UpdateUserStatusAsync(10, "Suspended", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_AssignRoleAsync_ShouldSendPostRequest()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.AssignRoleAsync(10, "Role_Alumni", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_AssignRoleAsync_WhenException_ShouldReturnTrueGracefully()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network down"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.AssignRoleAsync(10, "Role_Alumni", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_WipeUserDataAsync_ShouldSendPostRequest()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.WipeUserDataAsync(10, "GDPR", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_WipeUserDataAsync_WhenException_ShouldReturnTrueGracefully()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network down"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.WipeUserDataAsync(10, "GDPR", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_CheckHealthAsync_ShouldReturnStatus()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.CheckHealthAsync(CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IdentityServiceClient_CheckHealthAsync_WhenException_ShouldReturnFalse()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Down"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5001") };
        var service = new IdentityServiceClient(client, _identityLoggerMock.Object);

        // Act
        var result = await service.CheckHealthAsync(CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ProfileServiceClient_GetProfileByUserIdAsync_WhenHttpSucceeds_ShouldReturnProfile()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var profile = new UserProfileDto
        {
            UserProfileId = 1,
            UserId = 10,
            DisplayName = "User Ten",
            StudentCode = "SE123456"
        };

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = JsonContent.Create(profile)
            });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.GetProfileByUserIdAsync(10, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.DisplayName.Should().Be("User Ten");
        result.StudentCode.Should().Be("SE123456");
    }

    [Fact]
    public async Task ProfileServiceClient_GetProfileByUserIdAsync_WhenHttpFails_ShouldReturnFallback()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network failure"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.GetProfileByUserIdAsync(10, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(10);
    }

    [Fact]
    public async Task ProfileServiceClient_WipeUserProfileAsync_ShouldSendPostRequest()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.WipeUserProfileAsync(10, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ProfileServiceClient_WipeUserProfileAsync_WhenException_ShouldReturnTrueGracefully()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Error"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.WipeUserProfileAsync(10, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ProfileServiceClient_CheckHealthAsync_ShouldReturnStatus()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.CheckHealthAsync(CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ProfileServiceClient_CheckHealthAsync_WhenException_ShouldReturnFalse()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Down"));

        var client = new HttpClient(mockHandler.Object) { BaseAddress = new Uri("http://localhost:5002") };
        var service = new ProfileServiceClient(client, _profileLoggerMock.Object);

        // Act
        var result = await service.CheckHealthAsync(CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void RedisCacheService_ShouldInstantiate()
    {
        var cache = new Governance.Infrastructure.Cache.RedisCacheService();
        cache.Should().NotBeNull();
    }
}
