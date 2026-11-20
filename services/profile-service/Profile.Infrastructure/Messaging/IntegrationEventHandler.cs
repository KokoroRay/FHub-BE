using FHub.Messaging;
using Npgsql;

namespace Profile.Infrastructure.Messaging;

public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    public async Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
    {
        long? profileId = null;
        if (message.Source == "identity-service" && message.Kind == "entity.changed" && message.Schema == "Identity" && (message.Table == "Users" || message.Table == "Staff"))
        {
            if (!await ProjectionStore.ClaimVersion(connection, transaction, "Profile", message, ct)) return;
            var defaultName = message.Table == "Staff" ? $"Staff {message.Id}" : $"User {message.Id}";
            profileId = Convert.ToInt64(await Sql.Scalar(connection, transaction, """
                INSERT INTO "Profile"."UserProfiles" ("UserId","FullName","DeletedAt") VALUES (@p0,@p1,@p2::timestamp)
                ON CONFLICT ("UserId") DO UPDATE SET "DeletedAt"=EXCLUDED."DeletedAt"
                RETURNING "ProfileId"
                """, ct, message.Id, defaultName, message.DeletedAt));
        }
        else if (message.Source == "identity-service" && message.Kind == "profile.requested")
        {
            var userId = message.Data["user_id"]!.GetValue<long>();
            var name = message.Data["full_name"]!.GetValue<string>();
            profileId = Convert.ToInt64(await Sql.Scalar(connection, transaction, """
                INSERT INTO "Profile"."UserProfiles" ("UserId","FullName") VALUES (@p0,@p1)
                ON CONFLICT ("UserId") DO UPDATE SET "FullName"=CASE
                  WHEN "UserProfiles"."FullName" LIKE 'User %' THEN EXCLUDED."FullName" ELSE "UserProfiles"."FullName" END
                RETURNING "ProfileId"
                """, ct, userId, name));
        }
        else if (message.Source == "taxonomy-service" && message.Kind == "tags.merged")
        {
            var sources = message.Data["source_ids"]!.AsArray().Select(n => n!.GetValue<long>()).ToArray();
            var destination = message.Data["destination_id"]!.GetValue<long>();
            await Sql.Execute(connection, transaction, """
                WITH ranked AS (
                  SELECT "MutedTagId",row_number() OVER (PARTITION BY "ProfileId"
                    ORDER BY CASE WHEN "SemanticTagId"=@p1 THEN 0 ELSE 1 END,"MutedTagId") AS rn
                  FROM "Profile"."MutedTags" WHERE "SemanticTagId"=ANY(@p0) OR "SemanticTagId"=@p1)
                DELETE FROM "Profile"."MutedTags" t USING ranked r WHERE t."MutedTagId"=r."MutedTagId" AND r.rn>1;
                UPDATE "Profile"."MutedTags" SET "SemanticTagId"=@p1 WHERE "SemanticTagId"=ANY(@p0);
                """, ct, sources, destination);
        }
        if (profileId is > 0)
            await EventStore.Enqueue(connection, transaction, "Profile",
                await EventStore.Snapshot(connection, transaction, "Profile", "UserProfiles", "ProfileId", profileId.Value.ToString(), false, ct), ct);
    }
}
