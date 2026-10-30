using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Text.Json;

namespace FHub.Messaging;

public static class IntegrationRegistration
{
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

public sealed record KafkaSettings(string Service, string Schema, string Bootstrap, string[] Subscriptions);

public sealed class KafkaService<TContext>(IServiceScopeFactory scopes, KafkaSettings settings,
    IIntegrationEventHandler handler, ILogger<KafkaService<TContext>> logger) : BackgroundService where TContext : IntegrationDbContext
{
    private string ConnectionString()
    {
        using var scope = scopes.CreateScope();
        return scope.ServiceProvider.GetRequiredService<TContext>().Database.GetConnectionString()!;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Both loops live inside this service, using only this service's DB login.
        await Task.WhenAll(Publish(stoppingToken), Consume(stoppingToken));
    }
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
                if (!(bool)(await Sql.Scalar(connection, null, "SELECT pg_try_advisory_lock(hashtext(@p0))", ct, "publisher:" + settings.Service))!)
                { await Task.Delay(3000, ct); continue; }
                await EventStore.Bootstrap(connection, settings.Schema, ct);
                using var producer = new ProducerBuilder<string, string>(new ProducerConfig
                {
                    BootstrapServers = settings.Bootstrap, EnableIdempotence = true, Acks = Acks.All,
                    MessageTimeoutMs = 20000, ClientId = settings.Service + "-producer"
                }).Build();
                logger.LogInformation("Native Kafka publisher ready for {Service}", settings.Service);
                while (!ct.IsCancellationRequested)
                {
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
                        await Sql.Execute(connection, null, $"UPDATE {Sql.Name(settings.Schema)}.\"IntegrationOutbox\" SET \"PublishedAt\"=now() WHERE \"Sequence\"=@p0", ct, sequence);
                    }
                    if (batch.Count == 0) await Task.Delay(500, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Kafka publisher retry; local outbox retained"); await Delay(ct); }
        }
    }
    private async Task Consume(CancellationToken ct)
    {
        // Consume() blocks; keep it off the host's startup thread.
        await Task.Yield();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var connectionString = ConnectionString();
                await EventStore.Initialize(connectionString, settings.Schema, ct);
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
                        if (!settings.Subscriptions.Contains(message.Source) || record.Topic != IntegrationEvent.Topic(message.Source))
                            throw new InvalidOperationException("Event source does not match its topic");
                        // Retry this exact record; never advance past a failed message.
                        while (!ct.IsCancellationRequested)
                        {
                            try
                            {
                                await using var connection = new NpgsqlConnection(connectionString);
                                await connection.OpenAsync(ct);
                                await using var transaction = await connection.BeginTransactionAsync(ct);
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
    private static async Task Delay(CancellationToken ct)
    { try { await Task.Delay(3000, ct); } catch (OperationCanceledException) when (ct.IsCancellationRequested) { } }
}
