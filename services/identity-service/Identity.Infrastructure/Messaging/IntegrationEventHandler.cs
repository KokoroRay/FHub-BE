using FHub.Messaging;
using Npgsql;

namespace Identity.Infrastructure.Messaging;

// Handler tiếp nhận Integration Event từ các service khác để đồng bộ bảng projection trong schema Identity
public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    // Chỉ xử lý sự kiện thay đổi bảng UserProfiles từ profile-service và áp dụng vào ProjectionStore của schema Identity
    public Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
        => message.Source == "profile-service" && message.Schema == "Profile" && message.Table == "UserProfiles"
            ? ProjectionStore.Apply(connection, transaction, "Identity", message, ct) : Task.CompletedTask;
}
