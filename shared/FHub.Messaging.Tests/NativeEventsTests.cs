using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

public sealed class NativeEventsTests
{
    [Fact]
    public void EnvelopeDoesNotSerializeComputedPropertiesOrRequireANumericCommandKey()
    {
        var json = JsonSerializer.Serialize(new IntegrationEvent { Kind = "tags.merged", Key = "merge:123" }, IntegrationEvent.Json);
        Assert.DoesNotContain("deleted_at", json); Assert.DoesNotContain("\"id\"", json);
    }

    [Fact]
    public async Task AtomicCaptureRollbackAndServiceOwnedHandlers()
    {
        var admin = Environment.GetEnvironmentVariable("NATIVE_TEST_POSTGRES");
        if (string.IsNullOrEmpty(admin)) return; // CI always supplies a disposable PostgreSQL.
        var database = "fhub_native_test_" + Guid.NewGuid().ToString("N");
        await using var root = new NpgsqlConnection(admin);
        await root.OpenAsync();
        await Sql.Execute(root, null, $"CREATE DATABASE {Sql.Name(database)}");
        var builder = new NpgsqlConnectionStringBuilder(admin) { Database = database };
        var previous = Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS");
        Environment.SetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS", "not-used-for-outbox-tests:9092");
        try
        {
            var options = new DbContextOptionsBuilder<TestIdentityContext>().UseNpgsql(builder.ConnectionString).Options;
            await using var db = new TestIdentityContext(options);
            await db.Database.EnsureCreatedAsync();
            var user = new TestUser { AccountStatus = "ACTIVE", PasswordHash = "never-publish-this" };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            var payload = (string)(await Sql.Scalar(connection, null, "SELECT \"Payload\"::text FROM \"Identity\".\"IntegrationOutbox\" ORDER BY \"Sequence\" LIMIT 1"))!;
            Assert.DoesNotContain("never-publish", payload);
            Assert.DoesNotContain("PasswordHash", payload);
            var message = JsonSerializer.Deserialize<IntegrationEvent>(payload, IntegrationEvent.Json)! with { Source = "identity-service", Sequence = 1 };

            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                user.AccountStatus = "SUSPENDED";
                await db.SaveChangesAsync();
                await tx.RollbackAsync();
            }
            Assert.Equal(1L, await Sql.Scalar(connection, null, "SELECT count(*) FROM \"Identity\".\"IntegrationOutbox\""));
            Assert.Equal("ACTIVE", await Sql.Scalar(connection, null, "SELECT \"AccountStatus\" FROM \"Identity\".\"Users\""));

            await Sql.Execute(connection, null, """
                CREATE SCHEMA "Profile";
                CREATE TABLE "Profile"."UserProfiles" ("ProfileId" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                    "UserId" bigint UNIQUE,"FullName" text,"DeletedAt" timestamp);
                """);
            await EventStore.Initialize(builder.ConnectionString, "Profile");
            var profile = new Profile.Infrastructure.Messaging.IntegrationEventHandler();
            await Apply(connection, "Profile", profile, message);
            await Apply(connection, "Profile", profile, message);
            Assert.Equal(1L, await Sql.Scalar(connection, null, "SELECT count(*) FROM \"Profile\".\"UserProfiles\""));
            var disabled = message with { Sequence = 3, Data = new JsonObject { ["AccountStatus"] = "SUSPENDED" } };
            await Apply(connection, "Profile", profile, disabled);
            await Apply(connection, "Profile", profile, message with { Sequence = 2 });
            Assert.Equal(3L, await Sql.Scalar(connection, null, "SELECT max(\"Sequence\") FROM \"Profile\".\"IntegrationVersions\""));

            // One local transaction covers inbox + business change + outgoing event.
            var before = await Sql.Scalar(connection, null, "SELECT count(*) FROM \"Profile\".\"IntegrationOutbox\"");
            await using (var tx = await connection.BeginTransactionAsync())
            {
                await ProjectionStore.Receive(connection, tx, "Profile", message with { Sequence = 4 }, default);
                await profile.HandleAsync(connection, tx, message with { Sequence = 4 }, default);
                await tx.RollbackAsync();
            }
            Assert.Equal(before, await Sql.Scalar(connection, null, "SELECT count(*) FROM \"Profile\".\"IntegrationOutbox\""));
            Assert.Equal(0L, await Sql.Scalar(connection, null, "SELECT count(*) FROM \"Profile\".\"IntegrationInbox\" WHERE \"Sequence\"=4"));

            // Read model lives in the receiver's own schema and ignores stale delivery.
            await Sql.Execute(connection, null, "CREATE SCHEMA \"Governance\"");
            await EventStore.Initialize(builder.ConnectionString, "Governance");
            await using (var tx = await connection.BeginTransactionAsync())
            {
                await ProjectionStore.Apply(connection, tx, "Governance", message, default);
                await tx.CommitAsync();
            }
            Assert.Equal("ACTIVE", await Sql.Scalar(connection, null, "SELECT \"AccountStatus\" FROM \"Governance\".\"Read_Identity_Users\""));
            await using (var tx = await connection.BeginTransactionAsync())
            {
                var data = message.Data.DeepClone().AsObject();
                data["AccountStatus"] = "SUSPENDED";
                await ProjectionStore.Apply(connection, tx, "Governance", message with { Sequence = 3, Data = data }, default);
                await ProjectionStore.Apply(connection, tx, "Governance", message with { Sequence = 2 }, default);
                await tx.CommitAsync();
            }
            Assert.Equal("SUSPENDED", await Sql.Scalar(connection, null, "SELECT \"AccountStatus\" FROM \"Governance\".\"Read_Identity_Users\""));
        }
        finally
        {
            Environment.SetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS", previous);
            NpgsqlConnection.ClearAllPools();
            await Sql.Execute(root, null, $"DROP DATABASE {Sql.Name(database)} WITH (FORCE)");
        }
    }

    private static async Task Apply(NpgsqlConnection connection, string schema, IIntegrationEventHandler handler, IntegrationEvent message)
    {
        await using var tx = await connection.BeginTransactionAsync();
        if (await ProjectionStore.Receive(connection, tx, schema, message, default)) await handler.HandleAsync(connection, tx, message, default);
        await tx.CommitAsync();
    }

    private sealed class TestIdentityContext(DbContextOptions<TestIdentityContext> options) : IntegrationDbContext(options, "Identity")
    {
        public DbSet<TestUser> Users => Set<TestUser>();
        protected override void OnModelCreating(ModelBuilder model)
        {
            model.Entity<TestUser>().ToTable("Users", "Identity").HasKey(u => u.UserId);
            model.Entity<TestUser>().Property(u => u.UserId).ValueGeneratedOnAdd();
        }
    }
    private sealed class TestUser
    {
        public long UserId { get; set; }
        public string AccountStatus { get; set; } = "ACTIVE";
        public string? PasswordHash { get; set; }
    }
}
