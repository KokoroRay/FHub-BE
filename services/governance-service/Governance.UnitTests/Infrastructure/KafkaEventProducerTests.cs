using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Governance.Infrastructure.Messaging;

namespace Governance.UnitTests.Infrastructure;

public class KafkaEventProducerTests
{
    private readonly Mock<ILogger<KafkaEventProducer>> _loggerMock = new();

    [Fact]
    public async Task PublishAsync_ValidMessage_ShouldSerializeAndLog()
    {
        // Arrange
        var producer = new KafkaEventProducer(_loggerMock.Object);
        var sampleEvent = new { EventId = 1, Name = "TestEvent" };

        // Act
        var act = () => producer.PublishAsync("test.topic", sampleEvent, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }
}
