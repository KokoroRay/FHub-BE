using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FHub.Messaging;

// DbContext nền tảng tự động ghi nhận thay đổi entity vào bảng IntegrationOutbox theo mô hình Transactional Outbox.
public abstract class IntegrationDbContext(DbContextOptions options, string ownerSchema) : DbContext(options)
{
    // Tên schema PostgreSQL sở hữu DbContext này.
    public string OwnerSchema => ownerSchema;
    // Chỉ bật Messaging khi đang dùng PostgreSQL và đã cấu hình biến môi trường KAFKA_BOOTSTRAP_SERVERS.
    public bool MessagingEnabled => Database.IsNpgsql() && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS"));
    // Ghi đè SaveChanges đồng bộ để ủy quyền cho SaveChangesAsync có tích hợp Outbox.
    public override int SaveChanges(bool acceptAllChangesOnSuccess) => SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();
    // Lưu thay đổi EF Core đồng thời chụp Snapshot các bảng được export vào IntegrationOutbox trong cùng transaction.
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        if (!MessagingEnabled) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        await EventStore.Initialize(Database.GetConnectionString()!, ownerSchema, ct);
        ChangeTracker.DetectChanges();
        // Lọc các entity thuộc bảng được export có thay đổi thực sự (bỏ qua nếu chỉ chỉnh sửa các cột nhạy cảm).
        var changes = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && EventStore.ExportedTables(ownerSchema).Contains(e.Metadata.GetTableName())
            && (e.State != EntityState.Modified || e.Properties.Any(p => p.IsModified && !EventStore.Secrets.Contains(p.Metadata.Name))))
            .Select(e => (Entry: e, Deleted: e.State == EntityState.Deleted)).ToList();
        // Tự mở transaction nếu chưa có sẵn để đảm bảo lưu DB và ghi Outbox diễn ra nguyên tử (atomic).
        var ownsTransaction = Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await Database.BeginTransactionAsync(ct) : null;
        try
        {
            // Lưu dữ liệu trước để sinh khóa chính (identity), chưa gọi AcceptAllChanges phòng trường hợp rollback.
            var count = await base.SaveChangesAsync(false, ct);
            var connection = (NpgsqlConnection)Database.GetDbConnection();
            var tx = (NpgsqlTransaction)Database.CurrentTransaction!.GetDbTransaction();
            foreach (var (entry, deleted) in changes)
            {
                var key = entry.Metadata.FindPrimaryKey()!.Properties.Single();
                var keyName = key.GetColumnName();
                var value = Convert.ToString(entry.Property(key.Name).CurrentValue, System.Globalization.CultureInfo.InvariantCulture)!;
                await EventStore.Enqueue(connection, tx, ownerSchema,
                    await EventStore.Snapshot(connection, tx, ownerSchema, entry.Metadata.GetTableName()!, keyName, value, deleted, ct), ct);
            }
            if (transaction is not null) await transaction.CommitAsync(ct);
            if (acceptAllChangesOnSuccess) ChangeTracker.AcceptAllChanges();
            return count;
        }
        catch { if (transaction is not null) await transaction.RollbackAsync(ct); throw; }
    }
    // Đẩy trực tiếp một command/event liên dịch vụ tùy chỉnh vào bảng IntegrationOutbox.
    public async Task EnqueueCommand(string kind, string subject, object data, CancellationToken ct = default)
    {
        if (!MessagingEnabled) throw new InvalidOperationException("Kafka must be configured for cross-service commands");
        await EventStore.Initialize(Database.GetConnectionString()!, ownerSchema, ct);
        // Mở tạm kết nối nếu đang đóng và đóng lại sau khi ghi xong Outbox.
        var wasClosed = Database.GetDbConnection().State == System.Data.ConnectionState.Closed;
        if (wasClosed) await Database.OpenConnectionAsync(ct);
        try
        {
            await EventStore.Enqueue((NpgsqlConnection)Database.GetDbConnection(),
                (NpgsqlTransaction?)Database.CurrentTransaction?.GetDbTransaction(), ownerSchema,
                new() { Kind = kind, Key = subject, Data = JsonSerializer.SerializeToNode(data, IntegrationEvent.Json)!.AsObject() }, ct);
        }
        finally { if (wasClosed) await Database.CloseConnectionAsync(); }
    }
}
