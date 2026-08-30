using System.Threading.Tasks;

namespace Identity.Application.Interfaces;

public interface IEventProducer
{
    Task PublishAsync<T>(string topic, T message);
}
