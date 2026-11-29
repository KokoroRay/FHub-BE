using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;

namespace FHub.Messaging;

// Quản lý hạ tầng lưu trữ Event (Outbox, Inbox, Versions, Bootstrap) và chụp Snapshot dữ liệu trên PostgreSQL.
public static class EventStore
{
    // Khóa đồng bộ và cache trạng thái khởi tạo theo từng connection + schema để tránh chạy DDL lặp lại.
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();
    private static readonly ConcurrentDictionary<string, bool> Initialized = new();
    // Danh sách các cột nhạy cảm bị loại trừ khỏi Event Snapshot (mật khẩu, 2FA, trạng thái đăng nhập).
    public static readonly string[] Secrets = ["PasswordHash", "TwoFactorSecretEncrypted", "TwoFactorSecret", "TokenVersion", "FailedLoginCount", "LockedUntil", "PasswordChangedAt", "LastLoginAt"];
    // Danh sách các bảng nghiệp vụ được phép phát Event đồng bộ theo từng schema.
    public static string[] ExportedTables(string schema) => schema switch
    {
        "Identity" => ["Users", "Staff", "Roles"],
        "Profile" => ["UserProfiles"],
        "Content" => ["Questions", "Articles", "Answers", "Comments", "Workflows", "ContentTags", "StudyMaterials", "CourseReviews"],
        _ => []
    };

    // Khởi tạo các bảng hạ tầng Messaging (Outbox, Inbox, Versions, Bootstrap) cho schema nếu chưa tồn tại.
    public static async Task Initialize(string connectionString, string schema, CancellationToken ct = default)
    {
        var key = connectionString + schema;
        if (Initialized.ContainsKey(key)) return;
        // Dùng cơ chế double-check locking để chỉ chạy DDL một lần duy nhất cho mỗi cặp connection + schema.
        var gate = Locks.GetOrAdd(key, _ => new(1));
        await gate.WaitAsync(ct);
        try
        {
            if (Initialized.ContainsKey(key)) return;
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            var s = Sql.Name(schema);
            await Sql.Execute(connection, null, $"""
                CREATE TABLE IF NOT EXISTS {s}."IntegrationOutbox" (
                    "Sequence" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                    "Payload" jsonb NOT NULL, "CreatedAt" timestamptz NOT NULL DEFAULT now(), "PublishedAt" timestamptz);
                CREATE INDEX IF NOT EXISTS ix_integration_outbox_pending ON {s}."IntegrationOutbox" ("Sequence") WHERE "PublishedAt" IS NULL;
                CREATE TABLE IF NOT EXISTS {s}."IntegrationInbox" (
                    "Source" text NOT NULL, "Sequence" bigint NOT NULL, "AppliedAt" timestamptz NOT NULL DEFAULT now(), PRIMARY KEY ("Source", "Sequence"));
                CREATE TABLE IF NOT EXISTS {s}."IntegrationVersions" (
                    "Source" text NOT NULL, "Entity" text NOT NULL, "Key" text NOT NULL, "Sequence" bigint NOT NULL,
                    PRIMARY KEY ("Source", "Entity", "Key"));
                CREATE TABLE IF NOT EXISTS {s}."IntegrationBootstrap" ("Name" text PRIMARY KEY);
                """, ct);
            Initialized[key] = true;
        }
        finally { gate.Release(); }
    }

    // Ghi một IntegrationEvent vào bảng IntegrationOutbox dưới dạng JSONB trong cùng transaction hiện tại.
    public static async Task Enqueue(NpgsqlConnection connection, NpgsqlTransaction? transaction, string schema, IntegrationEvent message, CancellationToken ct = default)
    {
        await Sql.Execute(connection, transaction, $"INSERT INTO {Sql.Name(schema)}.\"IntegrationOutbox\" (\"Payload\") VALUES (@p0::jsonb)",
            ct, JsonSerializer.Serialize(message, IntegrationEvent.Json));
    }

    // Chụp trạng thái hiện tại của một bản ghi (cấu trúc cột và dữ liệu JSONB) để đóng gói thành IntegrationEvent.
    public static async Task<IntegrationEvent> Snapshot(NpgsqlConnection connection, NpgsqlTransaction? transaction, string schema, string table, string keyName, string key, bool deleted, CancellationToken ct)
    {
        // Đọc metadata tên và kiểu dữ liệu các cột từ catalog PostgreSQL, bỏ qua các cột nhạy cảm.
        var columns = new Dictionary<string, string>();
        await using (var query = new NpgsqlCommand("""
            SELECT a.attname,format_type(a.atttypid,a.atttypmod) FROM pg_attribute a
            JOIN pg_class c ON c.oid=a.attrelid JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=@s AND c.relname=@t AND a.attnum>0 AND NOT a.attisdropped ORDER BY a.attnum
            """, connection, transaction))
        {
            query.Parameters.AddWithValue("s", schema); query.Parameters.AddWithValue("t", table);
            await using var reader = await query.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                if (!Secrets.Contains(reader.GetString(0))) columns[reader.GetString(0)] = reader.GetString(1);
        }
        // Nếu bản ghi chưa bị xóa thì đọc dữ liệu dạng JSONB; nếu không còn tồn tại trong DB thì đánh dấu đã xóa.
        JsonObject data = new() { [keyName] = long.Parse(key) };
        if (!deleted)
        {
            var value = await Sql.Scalar(connection, transaction,
                $"SELECT to_jsonb(t)::text FROM {Sql.Name(schema)}.{Sql.Name(table)} t WHERE {Sql.Name(keyName)}=@p0", ct, long.Parse(key));
            if (value is null) deleted = true;
            else data = JsonNode.Parse((string)value)!.AsObject();
        }
        // Loại bỏ toàn bộ trường nhạy cảm khỏi payload trước khi tạo Event.
        foreach (var secret in Secrets) data.Remove(secret);
        return new() { Schema = schema, Table = table, KeyName = keyName, Key = key, Deleted = deleted, Columns = columns, Data = data };
    }

    // Đồng bộ snapshot dữ liệu ban đầu cho toàn bộ bảng được export của schema (chỉ chạy một lần duy nhất).
    public static async Task Bootstrap(NpgsqlConnection connection, string schema, CancellationToken ct)
    {
        await using var tx = await connection.BeginTransactionAsync(ct);
        var inserted = await Sql.Execute(connection, tx, $"INSERT INTO {Sql.Name(schema)}.\"IntegrationBootstrap\" VALUES ('native-events-v2') ON CONFLICT DO NOTHING", ct);
        if (inserted != 0)
        {
            foreach (var table in ExportedTables(schema))
            {
                // Khóa bảng chế độ SHARE trong thời gian ngắn để thứ tự bootstrap luôn đi trước các Event phát sinh sau đó.
                await Sql.Execute(connection, tx, $"LOCK TABLE {Sql.Name(schema)}.{Sql.Name(table)} IN SHARE MODE", ct);
                // Tìm tên cột khóa chính của bảng từ catalog PostgreSQL.
                var keyName = (string?)await Sql.Scalar(connection, tx, """
                    SELECT a.attname FROM pg_index i JOIN pg_class c ON c.oid=i.indrelid
                    JOIN pg_namespace n ON n.oid=c.relnamespace JOIN pg_attribute a ON a.attrelid=c.oid AND a.attnum=ANY(i.indkey)
                    WHERE i.indisprimary AND n.nspname=@p0 AND c.relname=@p1 LIMIT 1
                    """, ct, schema, table) ?? throw new InvalidOperationException("Missing owner primary key");
                var keys = new List<string>();
                await using (var query = new NpgsqlCommand($"SELECT {Sql.Name(keyName)}::text FROM {Sql.Name(schema)}.{Sql.Name(table)} ORDER BY {Sql.Name(keyName)}", connection, tx))
                await using (var reader = await query.ExecuteReaderAsync(ct))
                    while (await reader.ReadAsync(ct)) keys.Add(reader.GetString(0));
                // Nếu bảng rỗng thì phát Event entity.schema để phía consumer vẫn khởi tạo được bảng read-model.
                if (keys.Count == 0)
                    await Enqueue(connection, tx, schema, (await Snapshot(connection, tx, schema, table, keyName, "0", true, ct)) with { Kind = "entity.schema" }, ct);
                foreach (var key in keys)
                    await Enqueue(connection, tx, schema, await Snapshot(connection, tx, schema, table, keyName, key, false, ct), ct);
            }
        }
        await tx.CommitAsync(ct);
    }
}
