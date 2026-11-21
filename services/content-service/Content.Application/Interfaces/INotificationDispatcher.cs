using System.Threading;
using System.Threading.Tasks;

namespace Content.Application.Interfaces;

public interface INotificationDispatcher
{
    Task SendNotificationAsync(
        long recipientUserId,
        string type,
        string title,
        string message,
        string? actionUrl = null,
        string? targetType = null,
        long? targetId = null,
        CancellationToken ct = default);
}
