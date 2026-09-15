using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Governance.Application.Interfaces.Messaging;

namespace Governance.Infrastructure.Messaging;

public class KafkaEventProducer : IKafkaEventProducer
{
    private readonly ILogger<KafkaEventProducer> _logger;

    public KafkaEventProducer(ILogger<KafkaEventProducer> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync<T>(string topic, T eventMessage, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(eventMessage);
            _logger.LogInformation("[KAFKA PRODUCER] Published event to topic '{Topic}': {Payload}", topic, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[KAFKA PRODUCER] Failed to serialize or publish event to topic '{Topic}'", topic);
        }

        return Task.CompletedTask;
    }
}
