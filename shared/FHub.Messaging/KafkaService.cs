using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Text.Json;

namespace FHub.Messaging;

// Extension đăng ký hạ tầng Kafka Integration Events vào DI container.
public static class IntegrationRegistration
{
    // Đăng ký Event Handler, KafkaSettings và BackgroundService chạy Kafka (bỏ qua nếu chưa cấu hình KAFKA_BOOTSTRAP_SERVERS).
    public static IServiceCollection AddIntegrationEvents<TContext, THandler>(this IServiceCollection services,
        IConfiguration configuration, string service, string schema, params string[] subscriptions)
        where TContext : IntegrationDbContext where THandler : class, IIntegrationEventHandler
    {
        var bootstrap = configuration["KAFKA_BOOTSTRAP_SERVERS"];
        if (string.IsNullOrWhiteSpace(bootstrap)) return services;
        services.AddSingleton<IIntegrationEventHandler, THandler>();
        services.AddSingleton(new KafkaSettings(service, schema, bootstrap, subscriptions));
        services.AddHostedService<KafkaService<TContext>>();
        return services;
    }
}

// Cấu hình Kafka cho từng microservice: tên service, schema DB, địa chỉ bootstrap server và danh sách service đăng ký lắng nghe.
public sealed record KafkaSettings(string Service, string Schema, string Bootstrap, string[] Subscriptions);

// BackgroundService chạy song song vòng lặp Publish (Outbox -> Kafka) và Consume (Kafka -> Inbox/Handler).
public sealed class KafkaService<TContext>(IServiceScopeFactory scopes, KafkaSettings settings,
    IIntegrationEventHandler handler, ILogger<KafkaService<TContext>> logger) : BackgroundService where TContext : IntegrationDbContext
{
    // Lấy chuỗi kết nối PostgreSQL từ DbContext trong một DI scope mới.
    private string ConnectionString()
    {
        using var scope = scopes.CreateScope();
        return scope.ServiceProvider.GetRequiredService<TContext>().Database.GetConnectionString()!;
    }
    // Khởi chạy đồng thời hai vòng lặp Publish và Consume suốt vòng đời của host.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Cả hai vòng lặp đều chạy trong service này và chỉ dùng tài khoản DB riêng của service.
        await Task.WhenAll(Publish(stoppingToken), Consume(stoppingToken));
    }
    // Vòng lặp đọc các Event chưa gửi trong IntegrationOutbox và publish lên Kafka Topic của service.
    private async Task Publish(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var connectionString = ConnectionString();
                await EventStore.Initialize(connectionString, settings.Schema, ct);
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(ct);
                // Dùng PostgreSQL advisory lock để đảm bảo chỉ một instance làm publisher tại một thời điểm.
                if (!(bool)(await Sql.Scalar(connection, null, "SELECT pg_try_advisory_lock(hashtext(@p0))", ct, "publisher:" + settings.Service))!)
                { await Task.Delay(3000, ct); continue; }
                await EventStore.Bootstrap(connection, settings.Schema, ct);
                // Khởi tạo Kafka Producer bật idempotence và Acks.All để chống mất hoặc trùng lặp message.
                using var producer = new ProducerBuilder<string, string>(new ProducerConfig
                {
                    BootstrapServers = settings.Bootstrap, EnableIdempotence = true, Acks = Acks.All,
                    MessageTimeoutMs = 20000, ClientId = settings.Service + "-producer"
                }).Build();
                logger.LogInformation("Native Kafka publisher ready for {Service}", settings.Service);
                while (!ct.IsCancellationRequested)
                {
                    // Đọc theo lô tối đa 100 bản ghi Outbox chưa được publish theo thứ tự Sequence tăng dần.
                    var batch = new List<(long Sequence, string Payload)>();
                    await using (var query = new NpgsqlCommand($"SELECT \"Sequence\",\"Payload\"::text FROM {Sql.Name(settings.Schema)}.\"IntegrationOutbox\" WHERE \"PublishedAt\" IS NULL ORDER BY \"Sequence\" LIMIT 100", connection))
                    await using (var reader = await query.ExecuteReaderAsync(ct))
                        while (await reader.ReadAsync(ct)) batch.Add((reader.GetInt64(0), reader.GetString(1)));
                    foreach (var (sequence, payload) in batch)
                    {
                        var message = JsonSerializer.Deserialize<IntegrationEvent>(payload, IntegrationEvent.Json)! with { Sequence = sequence, Source = settings.Service };
                        await producer.ProduceAsync(IntegrationEvent.Topic(settings.Service), new()
                        {
                            Key = message.Schema + "." + message.Table + ":" + message.Key,
                            Value = JsonSerializer.Serialize(message, IntegrationEvent.Json)
                        }, ct);
                        // Đánh dấu thời điểm đã publish thành công lên Kafka.
                        await Sql.Execute(connection, null, $"UPDATE {Sql.Name(settings.Schema)}.\"IntegrationOutbox\" SET \"PublishedAt\"=now() WHERE \"Sequence\"=@p0", ct, sequence);
                    }
                    if (batch.Count == 0) await Task.Delay(500, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Kafka publisher retry; local outbox retained"); await Delay(ct); }
        }
    }
    // Vòng lặp lắng nghe Kafka Topic từ các service đã đăng ký, chống trùng lặp qua Inbox và gọi handler xử lý.
    private async Task Consume(CancellationToken ct)
    {
        // Consume() là thao tác đồng bộ gây block; nhường luồng để không chặn quá trình khởi động của host.
        await Task.Yield();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var connectionString = ConnectionString();
                await EventStore.Initialize(connectionString, settings.Schema, ct);
                // Khởi tạo Kafka Consumer với chế độ commit thủ công để chỉ xác nhận offset sau khi xử lý DB thành công.
                using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
                {
                    BootstrapServers = settings.Bootstrap, GroupId = "fhub." + settings.Service + ".v2",
                    ClientId = settings.Service + "-consumer", AutoOffsetReset = AutoOffsetReset.Earliest,
                    EnableAutoCommit = false, EnableAutoOffsetStore = false, MaxPollIntervalMs = 300000
                }).Build();
                consumer.Subscribe(settings.Subscriptions.Select(IntegrationEvent.Topic));
                logger.LogInformation("Native Kafka consumer ready for {Service}", settings.Service);
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        var record = consumer.Consume(ct);
                        var message = JsonSerializer.Deserialize<IntegrationEvent>(record.Message.Value, IntegrationEvent.Json)
                            ?? throw new InvalidOperationException("Empty Kafka event");
                        // Xác thực nguồn Event phải khớp với Topic và nằm trong danh sách service đã đăng ký.
                        if (!settings.Subscriptions.Contains(message.Source) || record.Topic != IntegrationEvent.Topic(message.Source))
                            throw new InvalidOperationException("Event source does not match its topic");
                        // Thử lại đúng bản ghi này cho đến khi thành công; không bao giờ bỏ qua message bị lỗi.
                        while (!ct.IsCancellationRequested)
                        {
                            try
                            {
                                await using var connection = new NpgsqlConnection(connectionString);
                                await connection.OpenAsync(ct);
                                await using var transaction = await connection.BeginTransactionAsync(ct);
                                // Chỉ gọi handler khi Event chưa tồn tại trong IntegrationInbox (đảm bảo idempotent).
                                if (await ProjectionStore.Receive(connection, transaction, settings.Schema, message, ct))
                                    await handler.HandleAsync(connection, transaction, message, ct);
                                await transaction.CommitAsync(ct);
                                consumer.Commit(record);
                                break;
                            }
                            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                            catch (Exception ex) { logger.LogError(ex, "Consumer retry source={Source} sequence={Sequence}", message.Source, message.Sequence); await Delay(ct); }
                        }
                    }
                }
                finally { consumer.Close(); }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Kafka consumer reconnecting"); await Delay(ct); }
        }
    }
    // Chờ 3 giây giữa các lần retry và thoát êm khi nhận tín hiệu hủy.
    private static async Task Delay(CancellationToken ct)
    { try { await Task.Delay(3000, ct); } catch (OperationCanceledException) when (ct.IsCancellationRequested) { } }
}
