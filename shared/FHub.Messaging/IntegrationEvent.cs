using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Npgsql;

namespace FHub.Messaging;

public sealed record IntegrationEvent
{
    public int Version { get; init; } = 2;
    public string Source { get; init; } = "";
    public long Sequence { get; init; }
    public string Kind { get; init; } = "entity.changed";
    public string Schema { get; init; } = "";
    public string Table { get; init; } = "";
    public string KeyName { get; init; } = "";
    public string Key { get; init; } = "";
    public bool Deleted { get; init; }
    public Dictionary<string, string> Columns { get; init; } = [];
    public JsonObject Data { get; init; } = [];
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    public static string Topic(string service) => $"fhub.{service}.events.v2";
    [System.Text.Json.Serialization.JsonIgnore]
    public long Id => long.Parse(Key, System.Globalization.CultureInfo.InvariantCulture);
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Active => !Deleted && Data["DeletedAt"] is null && Data["AccountStatus"]?.GetValue<string>() == "ACTIVE";
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DeletedAt => Deleted || Data["AccountStatus"]?.GetValue<string>() == "DELETED"
        ? Data["DeletedAt"]?.GetValue<string>() ?? DateTime.UtcNow.ToString("s") : Data["DeletedAt"]?.GetValue<string>();
}

public interface IIntegrationEventHandler
{
    Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct);
}

public static class Sql
{
    public static string Name(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
    public static async Task<int> Execute(NpgsqlConnection connection, NpgsqlTransaction? transaction, string query, CancellationToken ct = default, params object?[] args)
    {
        await using var command = new NpgsqlCommand(query, connection, transaction);
        for (var i = 0; i < args.Length; i++) command.Parameters.AddWithValue($"p{i}", args[i] ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync(ct);
    }
    public static async Task<object?> Scalar(NpgsqlConnection connection, NpgsqlTransaction? transaction, string query, CancellationToken ct = default, params object?[] args)
    {
        await using var command = new NpgsqlCommand(query, connection, transaction);
        for (var i = 0; i < args.Length; i++) command.Parameters.AddWithValue($"p{i}", args[i] ?? DBNull.Value);
        return await command.ExecuteScalarAsync(ct);
    }
    public static string ReadTable(string owner, string source, string table) => $"{Name(owner)}.{Name($"Read_{source}_{table}")}";
    public static void ValidateColumnType(string type)
    {
        if (!Regex.IsMatch(type, @"^(bigint|integer|smallint|text|boolean|date|timestamp(\([0-6]\))? (with|without) time zone|character varying(\([0-9]+\))?|numeric(\([0-9]+,[0-9]+\))?|real|double precision|uuid|jsonb?|bytea)$"))
            throw new InvalidOperationException($"Unsupported event column type: {type}");
    }
}
