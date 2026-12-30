using CvIa.IntegrationTests.Infrastructure;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-023 sur PostgreSQL : les gardes de la base, derrière celles de l'agrégat.</summary>
public sealed class PaymentsTablesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string StandardPackId = "0193f2c0-0000-7000-8000-000000000002";

    private string _connectionString = null!;

    public async ValueTask InitializeAsync() => _connectionString = await postgres.CreateMigratedDatabase();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task R4_the_migrations_give_Cameroon_mtn_momo_then_orange_money_through_notch_pay()
    {
        _connectionString = await postgres.CreateMigratedDatabase(simulatedPayments: false);

        var methods = await Query("SELECT method || ':' || provider FROM payment_methods WHERE country_code = 'CM' ORDER BY position");

        Assert.Equal(["mtn_momo:notchpay", "orange_money:notchpay"], methods);
    }

    [Fact]
    public async Task R10_the_database_refuses_a_second_purchase_entry_for_the_same_payment()
    {
        var userId = await InsertUser();
        var paymentId = Guid.CreateVersion7();
        await InsertPurchase(userId, paymentId);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertPurchase(userId, paymentId));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task R10_the_database_refuses_a_second_ending_for_the_same_payment()
    {
        var userId = await InsertUser();
        var (paymentId, stateId) = await InsertPayment(userId, "key-1");
        await InsertEnding(userId, paymentId, stateId, "confirmed");

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertEnding(userId, paymentId, stateId, "rejected"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task R7_the_database_refuses_the_same_idempotency_key_twice_for_an_account()
    {
        var userId = await InsertUser();
        await InsertPayment(userId, "key-1");

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertPayment(userId, "key-1"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task I1_the_database_refuses_a_second_launch_for_the_same_payment()
    {
        var userId = await InsertUser();
        var (_, stateId) = await InsertPayment(userId, "key-1");
        await InsertLaunch(userId, stateId);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertLaunch(userId, stateId));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    // --- Mise en place ---

    private async Task<Guid> InsertUser()
    {
        var userId = Guid.CreateVersion7();
        await Execute(
            "INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES (@id, 'CM', 'fr', NULL, 0)",
            ("id", userId));
        return userId;
    }

    private async Task<(Guid PaymentId, Guid StateId)> InsertPayment(Guid userId, string key)
    {
        var paymentId = Guid.CreateVersion7();
        var stateId = Guid.CreateVersion7();
        await Execute(
            $"""
            INSERT INTO payments (id, user_id, pack_id, credits, amount_minor, currency, version) VALUES (@payment, @user, '{StandardPackId}', 30, 2500, 'XAF', 0);
            INSERT INTO payment_states (id, user_id, payment_id, step, requested_at) VALUES (@state, @user, @payment, 'paid', now());
            INSERT INTO payment_collections (state_id, user_id, provider, method, idempotency_key)
                VALUES (@state, @user, 'simulator', 'mtn_momo', @key);
            """,
            ("payment", paymentId), ("state", stateId), ("user", userId), ("key", key));
        return (paymentId, stateId);
    }

    private Task InsertLaunch(Guid userId, Guid stateId) =>
        Execute(
            "INSERT INTO payment_launches (state_id, user_id, provider, provider_ref) VALUES (@state, @user, 'simulator', @ref)",
            ("state", stateId), ("user", userId), ("ref", $"sim-{stateId:N}"));

    private Task InsertEnding(Guid userId, Guid paymentId, Guid stateId, string outcome) =>
        Execute(
            """
            INSERT INTO payment_completed_steps (state_id, user_id, payment_id, step, outcome, completed_by, completed_at)
                VALUES (@state, @user, @payment, 'paid', @outcome, 'webhook:simulator', now())
            """,
            ("state", stateId), ("user", userId), ("payment", paymentId), ("outcome", outcome));

    private Task InsertPurchase(Guid userId, Guid paymentId) =>
        Execute(
            "INSERT INTO credit_entries (id, user_id, kind, amount, source_id, expires_at, created_at) VALUES (@id, @user, 'purchase', 30, @source, NULL, now())",
            ("id", Guid.CreateVersion7()), ("user", userId), ("source", paymentId));

    private async Task Execute(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<string>> Query(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}