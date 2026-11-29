using FHub.Messaging;
using Npgsql;

namespace Governance.Infrastructure.Messaging;

// Bộ xử lý sự kiện tích hợp (Integration Event) đồng bộ dữ liệu chiếu từ các microservice khác sang schema Governance
public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    // Xử lý từng sự kiện đến: cập nhật bảng projection và đồng bộ vòng đời tài khoản nhân sự (Staff)
    public async Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
    {
        // Áp dụng bản ghi projection cho các bảng được xuất từ identity-service, profile-service và content-service
        if ((message.Source == "identity-service" && message.Schema == "Identity" && EventStore.ExportedTables("Identity").Contains(message.Table))
            || (message.Source == "profile-service" && message.Schema == "Profile" && message.Table == "UserProfiles")
            || (message.Source == "content-service" && message.Schema == "Content" && EventStore.ExportedTables("Content").Contains(message.Table)))
            await ProjectionStore.Apply(connection, transaction, "Governance", message, ct);

        // Khi bảng Staff bên Identity thay đổi, tự động tạo hoặc cập nhật trạng thái IsActive cho GovernanceAccounts
        if (message.Source == "identity-service" && message.Kind == "entity.changed" && message.Schema == "Identity" && message.Table == "Staff")
        {
            // Kiểm tra phiên bản sự kiện để đảm bảo xử lý lũy đẳng (idempotent), tránh ghi đè dữ liệu cũ
            if (!await ProjectionStore.ClaimVersion(connection, transaction, "Governance", message with { Table = "StaffLifecycle" }, ct)) return;
            await Sql.Execute(connection, transaction, """
                INSERT INTO "Governance"."GovernanceAccounts" ("StaffId","IsActive") VALUES (@p0,@p1)
                ON CONFLICT ("StaffId") DO UPDATE SET "IsActive"=EXCLUDED."IsActive"
                """, ct, message.Id, message.Active);
        }
    }
}
