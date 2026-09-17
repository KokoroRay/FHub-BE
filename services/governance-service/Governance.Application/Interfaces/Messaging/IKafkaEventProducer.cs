using System.Threading;
using System.Threading.Tasks;

namespace Governance.Application.Interfaces.Messaging;

public interface IKafkaEventProducer
{
    Task PublishAsync<T>(string topic, T eventMessage, CancellationToken cancellationToken = default);
}
