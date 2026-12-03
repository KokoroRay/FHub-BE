using System.Threading;
using System.Threading.Tasks;

namespace Content.Application.Interfaces;

// Giao diện gửi thông báo tới người dùng (qua dịch vụ thông báo nội bộ/sự kiện).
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

    Task BroadcastRoomEventAsync(
        string room,
        string eventType,
        object payload,
        CancellationToken ct = default);
}
