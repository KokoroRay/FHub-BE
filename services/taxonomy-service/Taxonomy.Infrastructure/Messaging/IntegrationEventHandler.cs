using FHub.Messaging;
using Npgsql;

namespace Taxonomy.Infrastructure.Messaging;

public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    public Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
        => message.Source == "content-service" && message.Schema == "Content" && message.Table == "ContentTags"
            ? ProjectionStore.Apply(connection, transaction, "Taxonomy", message, ct) : Task.CompletedTask;
}
