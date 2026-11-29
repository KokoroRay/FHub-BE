using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Npgsql;

namespace FHub.Messaging;

// Gói tin Event chuẩn hóa dùng để truyền dữ liệu đồng bộ giữa các microservice qua Kafka.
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
    // Bản đồ tên cột và kiểu dữ liệu PostgreSQL để consumer tự động tạo/cập nhật bảng projection.
    public Dictionary<string, string> Columns { get; init; } = [];
    // Payload dữ liệu bản ghi hoặc nội dung command dưới dạng JSON object.
    public JsonObject Data { get; init; } = [];
    // Cấu hình serialize/deserialize JSON thống nhất theo chuẩn snake_case.
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    // Sinh tên Kafka Topic theo quy ước cho từng service.
    public static string Topic(string service) => $"fhub.{service}.events.v2";
    // Khóa chính dạng số nguyên parse từ trường Key.
    [System.Text.Json.Serialization.JsonIgnore]
    public long Id => long.Parse(Key, System.Globalization.CultureInfo.InvariantCulture);
    // Kiểm tra bản ghi tài khoản có đang hoạt động (chưa xóa và trạng thái ACTIVE) hay không.
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Active => !Deleted && Data["DeletedAt"] is null && Data["AccountStatus"]?.GetValue<string>() == "ACTIVE";
    // Trả về thời điểm xóa của bản ghi (tự lấy UTC hiện tại nếu đã bị xóa nhưng chưa có mốc DeletedAt).
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DeletedAt => Deleted || Data["AccountStatus"]?.GetValue<string>() == "DELETED"
        ? Data["DeletedAt"]?.GetValue<string>() ?? DateTime.UtcNow.ToString("s") : Data["DeletedAt"]?.GetValue<string>();
}

// Giao diện xử lý IntegrationEvent phía consumer trong cùng transaction với bảng Inbox.
public interface IIntegrationEventHandler
{
    // Xử lý một IntegrationEvent nhận được từ Kafka trong transaction PostgreSQL hiện tại.
    Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct);
}

// Tiện ích thực thi câu lệnh SQL tham số hóa và kiểm tra an toàn định danh, kiểu cột trên PostgreSQL.
public static class Sql
{
    // Bọc tên bảng/cột trong dấu ngoặc kép để chống SQL injection và tránh xung đột từ khóa.
    public static string Name(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
    // Thực thi câu lệnh SQL không trả về tập kết quả (INSERT/UPDATE/DELETE/DDL) với tham số @p0, @p1...
    public static async Task<int> Execute(NpgsqlConnection connection, NpgsqlTransaction? transaction, string query, CancellationToken ct = default, params object?[] args)
    {
        await using var command = new NpgsqlCommand(query, connection, transaction);
        for (var i = 0; i < args.Length; i++) command.Parameters.AddWithValue($"p{i}", args[i] ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync(ct);
    }
    // Thực thi câu lệnh SQL và trả về giá trị đơn đầu tiên.
    public static async Task<object?> Scalar(NpgsqlConnection connection, NpgsqlTransaction? transaction, string query, CancellationToken ct = default, params object?[] args)
    {
        await using var command = new NpgsqlCommand(query, connection, transaction);
        for (var i = 0; i < args.Length; i++) command.Parameters.AddWithValue($"p{i}", args[i] ?? DBNull.Value);
        return await command.ExecuteScalarAsync(ct);
    }
    // Tạo tên bảng read-model cục bộ theo quy ước owner."Read_{source}_{table}".
    public static string ReadTable(string owner, string source, string table) => $"{Name(owner)}.{Name($"Read_{source}_{table}")}";
    // Kiểm tra whitelist kiểu dữ liệu PostgreSQL hợp lệ trước khi chạy DDL trên bảng projection.
    public static void ValidateColumnType(string type)
    {
        if (!Regex.IsMatch(type, @"^(bigint|integer|smallint|text|boolean|date|timestamp(\([0-6]\))? (with|without) time zone|character varying(\([0-9]+\))?|numeric(\([0-9]+,[0-9]+\))?|real|double precision|uuid|jsonb?|bytea)$"))
            throw new InvalidOperationException($"Unsupported event column type: {type}");
    }
}
