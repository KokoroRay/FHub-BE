using FHub.Messaging;
using Npgsql;

namespace Identity.Infrastructure.Messaging;

public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    public Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
        => message.Source == "profile-service" && message.Schema == "Profile" && message.Table == "UserProfiles"
            ? ProjectionStore.Apply(connection, transaction, "Identity", message, ct) : Task.CompletedTask;
}
