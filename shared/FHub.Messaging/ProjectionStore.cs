using Npgsql;
using System.Text.Json;

namespace FHub.Messaging;

// Quản lý đồng bộ bảng đọc cục bộ (read-model projection), kiểm soát thứ tự phiên bản và chống trùng lặp Inbox.
public static class ProjectionStore
{
    // Áp dụng IntegrationEvent vào bảng read-model cục bộ (tự tạo/cập nhật cột và upsert/xóa bản ghi).
    public static async Task Apply(NpgsqlConnection connection, NpgsqlTransaction transaction, string owner, IntegrationEvent message, CancellationToken ct)
    {
        if (message.Kind is not ("entity.changed" or "entity.schema")) return;
        if (!message.Columns.ContainsKey(message.KeyName)) throw new InvalidOperationException("Event key has no column definition");
        var table = Sql.ReadTable(owner, message.Schema, message.Table);
        // Kiểm tra kiểu dữ liệu tất cả cột theo whitelist trước khi sinh câu lệnh DDL.
        foreach (var type in message.Columns.Values) Sql.ValidateColumnType(type);
        // Đọc danh sách cột hiện có của bảng read-model để đồng bộ cấu trúc schema.
        var existing = new Dictionary<string, string>();
        await using (var query = new NpgsqlCommand("""
            SELECT a.attname,format_type(a.atttypid,a.atttypmod) FROM pg_attribute a
            WHERE a.attrelid=to_regclass(@table) AND a.attnum>0 AND NOT a.attisdropped
            """, connection, transaction))
        {
            query.Parameters.AddWithValue("table", table);
            await using var reader = await query.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) existing[reader.GetString(0)] = reader.GetString(1);
        }
        // Nếu bảng chưa tồn tại thì tạo mới; nếu đã có thì bổ sung cột mới hoặc cập nhật kiểu dữ liệu cột.
        if (existing.Count == 0)
        {
            var definitions = string.Join(",", message.Columns.Select(c => $"{Sql.Name(c.Key)} {c.Value}"));
            await Sql.Execute(connection, transaction, $"CREATE TABLE IF NOT EXISTS {table} ({definitions}, PRIMARY KEY ({Sql.Name(message.KeyName)}))", ct);
        }
        else foreach (var column in message.Columns)
        {
            if (!existing.ContainsKey(column.Key))
                await Sql.Execute(connection, transaction, $"ALTER TABLE {table} ADD COLUMN {Sql.Name(column.Key)} {column.Value}", ct);
            else if (existing[column.Key] != column.Value)
                await Sql.Execute(connection, transaction, $"ALTER TABLE {table} ALTER COLUMN {Sql.Name(column.Key)} TYPE {column.Value}", ct);
        }
        // Dừng lại nếu chỉ là Event đồng bộ cấu trúc bảng hoặc Event cũ hơn phiên bản đã lưu.
        if (message.Kind == "entity.schema") return;
        if (!await ClaimVersion(connection, transaction, owner, message, ct)) return;
        if (message.Deleted)
        {
            await Sql.Execute(connection, transaction, $"DELETE FROM {table} WHERE {Sql.Name(message.KeyName)}=@p0", ct, message.Id);
            return;
        }
        // Upsert bản ghi từ JSONB vào bảng read-model bằng jsonb_populate_record.
        var fields = string.Join(",", message.Columns.Keys.Select(Sql.Name));
        var updates = string.Join(",", message.Columns.Keys.Where(k => k != message.KeyName).Select(k => $"{Sql.Name(k)}=EXCLUDED.{Sql.Name(k)}"));
        await Sql.Execute(connection, transaction, $"""
            INSERT INTO {table} ({fields}) SELECT {fields} FROM jsonb_populate_record(NULL::{table}, @p0::jsonb)
            ON CONFLICT ({Sql.Name(message.KeyName)}) DO UPDATE SET {updates}
            """, ct, message.Data.ToJsonString());
    }

    // Cập nhật Sequence mới nhất cho thực thể trong IntegrationVersions; trả về false nếu Event đã cũ hơn phiên bản hiện tại.
    public static async Task<bool> ClaimVersion(NpgsqlConnection connection, NpgsqlTransaction transaction, string owner, IntegrationEvent message, CancellationToken ct)
    {
        return await Sql.Execute(connection, transaction, $"""
            INSERT INTO {Sql.Name(owner)}."IntegrationVersions" ("Source","Entity","Key","Sequence") VALUES (@p0,@p1,@p2,@p3)
            ON CONFLICT ("Source","Entity","Key") DO UPDATE SET "Sequence"=EXCLUDED."Sequence"
            WHERE {Sql.Name(owner)}."IntegrationVersions"."Sequence" < EXCLUDED."Sequence"
            """, ct, message.Source, message.Schema + "." + message.Table, message.Key, message.Sequence) != 0;
    }

    // Ghi nhận Event vào IntegrationInbox để chống xử lý trùng lặp (trả về false nếu đã từng nhận).
    public static async Task<bool> Receive(NpgsqlConnection connection, NpgsqlTransaction transaction, string owner, IntegrationEvent message, CancellationToken ct)
    {
        if (message.Version != 2 || message.Sequence <= 0) throw new InvalidOperationException("Unsupported event envelope");
        return await Sql.Execute(connection, transaction,
            $"INSERT INTO {Sql.Name(owner)}.\"IntegrationInbox\" (\"Source\",\"Sequence\") VALUES (@p0,@p1) ON CONFLICT DO NOTHING", ct,
            message.Source, message.Sequence) != 0;
    }
}
