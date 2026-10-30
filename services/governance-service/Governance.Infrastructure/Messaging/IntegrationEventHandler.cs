using FHub.Messaging;
using Npgsql;

namespace Governance.Infrastructure.Messaging;

public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    public async Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
    {
        if ((message.Source == "identity-service" && message.Schema == "Identity" && EventStore.ExportedTables("Identity").Contains(message.Table))
            || (message.Source == "profile-service" && message.Schema == "Profile" && message.Table == "UserProfiles")
            || (message.Source == "content-service" && message.Schema == "Content" && EventStore.ExportedTables("Content").Contains(message.Table)))
            await ProjectionStore.Apply(connection, transaction, "Governance", message, ct);
        if (message.Source == "identity-service" && message.Kind == "entity.changed" && message.Schema == "Identity" && message.Table == "Staff")
        {
            if (!await ProjectionStore.ClaimVersion(connection, transaction, "Governance", message with { Table = "StaffLifecycle" }, ct)) return;
            await Sql.Execute(connection, transaction, """
                INSERT INTO "Governance"."GovernanceAccounts" ("StaffId","IsActive") VALUES (@p0,@p1)
                ON CONFLICT ("StaffId") DO UPDATE SET "IsActive"=EXCLUDED."IsActive"
                """, ct, message.Id, message.Active);
        }
    }
}
