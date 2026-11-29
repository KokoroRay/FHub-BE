using FHub.Messaging;
using Npgsql;

namespace Taxonomy.Infrastructure.Messaging;

// Trình xử lý sự kiện tích hợp đồng bộ dữ liệu chiếu (projection) từ các dịch vụ khác sang schema Taxonomy
public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    // Chỉ xử lý sự kiện đồng bộ bảng ContentTags từ content-service và áp dụng vào ProjectionStore của Taxonomy
    public Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
        => message.Source == "content-service" && message.Schema == "Content" && message.Table == "ContentTags"
            ? ProjectionStore.Apply(connection, transaction, "Taxonomy", message, ct) : Task.CompletedTask;
}
