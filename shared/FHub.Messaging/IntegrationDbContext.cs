using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FHub.Messaging;

public abstract class IntegrationDbContext(DbContextOptions options, string ownerSchema) : DbContext(options)
{
    public string OwnerSchema => ownerSchema;
    public bool MessagingEnabled => Database.IsNpgsql() && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS"));
    public override int SaveChanges(bool acceptAllChangesOnSuccess) => SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        if (!MessagingEnabled) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        await EventStore.Initialize(Database.GetConnectionString()!, ownerSchema, ct);
        ChangeTracker.DetectChanges();
        var changes = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && EventStore.ExportedTables(ownerSchema).Contains(e.Metadata.GetTableName())
            && (e.State != EntityState.Modified || e.Properties.Any(p => p.IsModified && !EventStore.Secrets.Contains(p.Metadata.Name))))
            .Select(e => (Entry: e, Deleted: e.State == EntityState.Deleted)).ToList();
        var ownsTransaction = Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await Database.BeginTransactionAsync(ct) : null;
        try
        {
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
    public async Task EnqueueCommand(string kind, string subject, object data, CancellationToken ct = default)
    {
        if (!MessagingEnabled) throw new InvalidOperationException("Kafka must be configured for cross-service commands");
        await EventStore.Initialize(Database.GetConnectionString()!, ownerSchema, ct);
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
