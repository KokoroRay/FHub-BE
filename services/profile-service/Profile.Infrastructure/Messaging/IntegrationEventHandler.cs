using FHub.Messaging;
using Npgsql;

namespace Profile.Infrastructure.Messaging;

// Consumer xử lý các Integration Event gửi tới từ identity-service và taxonomy-service
public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    // Xử lý sự kiện đồng bộ hồ sơ (tạo/xóa mềm UserProfile) và gộp tag bị chặn (MutedTags) trong cùng transaction
    public async Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
    {
        long? profileId = null;
        if (message.Source == "identity-service" && message.Kind == "entity.changed" && message.Schema == "Identity" && (message.Table == "Users" || message.Table == "Staff"))
        {
            // Kiểm tra phiên bản sự kiện để đảm bảo xử lý lũy đẳng (tránh ghi đè bởi sự kiện cũ)
            if (!await ProjectionStore.ClaimVersion(connection, transaction, "Profile", message, ct)) return;
            var defaultName = message.Table == "Staff" ? $"Staff {message.Id}" : $"User {message.Id}";
            // Tạo hồ sơ mặc định nếu chưa có hoặc đồng bộ trạng thái DeletedAt khi User/Staff thay đổi
            profileId = Convert.ToInt64(await Sql.Scalar(connection, transaction, """
                INSERT INTO "Profile"."UserProfiles" ("UserId","FullName","DeletedAt") VALUES (@p0,@p1,@p2::timestamp)
                ON CONFLICT ("UserId") DO UPDATE SET "DeletedAt"=EXCLUDED."DeletedAt"
                RETURNING "ProfileId"
                """, ct, message.Id, defaultName, message.DeletedAt));
        }
        else if (message.Source == "identity-service" && message.Kind == "profile.requested")
        {
            // Khởi tạo hồ sơ với họ tên thật khi người dùng mới đăng ký; chỉ ghi đè FullName nếu đang là tên mặc định "User ..."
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
            // Khi taxonomy-service gộp tag: xóa các bản ghi MutedTag bị trùng trong cùng Profile rồi cập nhật sang tag đích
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
        // Đẩy sự kiện snapshot UserProfile vào outbox nếu có hồ sơ vừa được tạo hoặc cập nhật
        if (profileId is > 0)
            await EventStore.Enqueue(connection, transaction, "Profile",
                await EventStore.Snapshot(connection, transaction, "Profile", "UserProfiles", "ProfileId", profileId.Value.ToString(), false, ct), ct);
    }
}
