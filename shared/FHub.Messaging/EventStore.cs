using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;

namespace FHub.Messaging;

public static class EventStore
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();
    private static readonly ConcurrentDictionary<string, bool> Initialized = new();
    public static readonly string[] Secrets = ["PasswordHash", "TwoFactorSecretEncrypted", "TwoFactorSecret", "TokenVersion", "FailedLoginCount", "LockedUntil", "PasswordChangedAt", "LastLoginAt"];
    public static string[] ExportedTables(string schema) => schema switch
    {
        "Identity" => ["Users", "Staff", "Roles"],
        "Profile" => ["UserProfiles"],
        "Content" => ["Questions", "Articles", "Answers", "Comments", "Workflows", "ContentTags", "StudyMaterials", "CourseReviews"],
        _ => []
    };

    public static async Task Initialize(string connectionString, string schema, CancellationToken ct = default)
    {
        var key = connectionString + schema;
        if (Initialized.ContainsKey(key)) return;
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

    public static async Task Enqueue(NpgsqlConnection connection, NpgsqlTransaction? transaction, string schema, IntegrationEvent message, CancellationToken ct = default)
    {
        await Sql.Execute(connection, transaction, $"INSERT INTO {Sql.Name(schema)}.\"IntegrationOutbox\" (\"Payload\") VALUES (@p0::jsonb)",
            ct, JsonSerializer.Serialize(message, IntegrationEvent.Json));
    }

    public static async Task<IntegrationEvent> Snapshot(NpgsqlConnection connection, NpgsqlTransaction? transaction, string schema, string table, string keyName, string key, bool deleted, CancellationToken ct)
    {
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
        JsonObject data = new() { [keyName] = long.Parse(key) };
        if (!deleted)
        {
            var value = await Sql.Scalar(connection, transaction,
                $"SELECT to_jsonb(t)::text FROM {Sql.Name(schema)}.{Sql.Name(table)} t WHERE {Sql.Name(keyName)}=@p0", ct, long.Parse(key));
            if (value is null) deleted = true;
            else data = JsonNode.Parse((string)value)!.AsObject();
        }
        foreach (var secret in Secrets) data.Remove(secret);
        return new() { Schema = schema, Table = table, KeyName = keyName, Key = key, Deleted = deleted, Columns = columns, Data = data };
    }

    public static async Task Bootstrap(NpgsqlConnection connection, string schema, CancellationToken ct)
    {
        await using var tx = await connection.BeginTransactionAsync(ct);
        var inserted = await Sql.Execute(connection, tx, $"INSERT INTO {Sql.Name(schema)}.\"IntegrationBootstrap\" VALUES ('native-events-v2') ON CONFLICT DO NOTHING", ct);
        if (inserted != 0)
        {
            foreach (var table in ExportedTables(schema))
            {
                // Hold writers briefly so bootstrap sequence precedes subsequent request events.
                await Sql.Execute(connection, tx, $"LOCK TABLE {Sql.Name(schema)}.{Sql.Name(table)} IN SHARE MODE", ct);
                var keyName = (string?)await Sql.Scalar(connection, tx, """
                    SELECT a.attname FROM pg_index i JOIN pg_class c ON c.oid=i.indrelid
                    JOIN pg_namespace n ON n.oid=c.relnamespace JOIN pg_attribute a ON a.attrelid=c.oid AND a.attnum=ANY(i.indkey)
                    WHERE i.indisprimary AND n.nspname=@p0 AND c.relname=@p1 LIMIT 1
                    """, ct, schema, table) ?? throw new InvalidOperationException("Missing owner primary key");
                var keys = new List<string>();
                await using (var query = new NpgsqlCommand($"SELECT {Sql.Name(keyName)}::text FROM {Sql.Name(schema)}.{Sql.Name(table)} ORDER BY {Sql.Name(keyName)}", connection, tx))
                await using (var reader = await query.ExecuteReaderAsync(ct))
                    while (await reader.ReadAsync(ct)) keys.Add(reader.GetString(0));
                if (keys.Count == 0)
                    await Enqueue(connection, tx, schema, (await Snapshot(connection, tx, schema, table, keyName, "0", true, ct)) with { Kind = "entity.schema" }, ct);
                foreach (var key in keys)
                    await Enqueue(connection, tx, schema, await Snapshot(connection, tx, schema, table, keyName, key, false, ct), ct);
            }
        }
        await tx.CommitAsync(ct);
    }
}
