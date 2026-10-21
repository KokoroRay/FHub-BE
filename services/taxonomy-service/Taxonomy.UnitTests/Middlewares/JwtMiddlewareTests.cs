using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Taxonomy.API.Middlewares;
using Xunit;

namespace Taxonomy.UnitTests.Middlewares;

public class JwtMiddlewareTests
{
    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var wasNextCalled = false;
        RequestDelegate next = ctx =>
        {
            wasNextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new JwtMiddleware(next);

        // Act
        await middleware.Invoke(context);

        // Assert
        wasNextCalled.Should().BeTrue();
    }
}
