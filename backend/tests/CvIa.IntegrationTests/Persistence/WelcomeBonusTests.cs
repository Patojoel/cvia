using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-020 sur PostgreSQL : le vrai relais livre « numéro vérifié » à <c>Billing</c>, qui écrit le grand livre et le solde.</summary>
public sealed class WelcomeBonusTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumberFingerprint Fingerprint = PhoneNumberFingerprint.FromBytes(Enumerable.Repeat((byte)7, 32).ToArray());

    private readonly FakeTimeProvider _time = new(Now.AddMinutes(1));
    private string _connectionString = null!;
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:CvIa"] = _connectionString }).Build();
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddInfrastructure(configuration)
            .AddSingleton<TimeProvider>(_time)
            .AddScoped<ICommandHandler<SaveUserCommand, int>, SaveUserHandler>()
            .BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task S1_R4_R7_a_verified_number_receives_5_credits_in_the_ledger_and_the_balance()
    {
        var userId = await Register("+237612345678");

        await Relay();

        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM credit_entries"));
        Assert.Equal(userId, await Scalar<Guid>("SELECT user_id FROM credit_entries"));
        Assert.Equal("welcome_bonus", await Scalar<string>("SELECT kind FROM credit_entries"));
        Assert.Equal(5, await Scalar<int>("SELECT amount FROM credit_entries"));
        Assert.Equal(Now.AddMinutes(1).UtcDateTime, await Scalar<DateTime>("SELECT created_at FROM credit_entries"));
        Assert.Equal(Now.AddMinutes(1).AddDays(90).UtcDateTime, await Scalar<DateTime>("SELECT expires_at FROM credit_entries"));
        Assert.Equal(5, await Scalar<int>($"SELECT available FROM credit_balances WHERE user_id = '{userId}'"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM welcome_bonus_grants"));
    }

    [Fact]
    public async Task S3_R1_a_number_already_credited_gives_nothing_to_a_new_account()
    {
        await Register("+237612345678");
        await Relay();
        var newAccount = await Register("+237698765432");

        await Relay();

        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM credit_entries"));
        Assert.Equal(0, await Scalar<int>($"SELECT count(*)::int FROM credit_balances WHERE user_id = '{newAccount}'"));
    }

    [Fact]
    public async Task S4_R5_the_same_announcement_delivered_again_credits_only_once()
    {
        await Register("+237612345678");
        await Relay();
        await Execute("DELETE FROM processed_events; UPDATE outbox_messages SET processed_at = NULL, attempts = 0");

        await Relay();

        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM credit_entries"));
        Assert.Equal(5, await Scalar<int>("SELECT available FROM credit_balances"));
    }

    [Fact]
    public async Task R8_the_database_refuses_a_negative_balance()
    {
        await Register("+237612345678");
        await Relay();

        var error = await Assert.ThrowsAsync<PostgresException>(() => Execute("UPDATE credit_balances SET available = -1"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [Fact]
    public async Task R6_the_ledger_refuses_a_zero_amount_and_an_unknown_kind()
    {
        var userId = await Register("+237612345678");
        await Relay();

        var zero = await Assert.ThrowsAsync<PostgresException>(() => Execute(
            $"INSERT INTO credit_entries (id, user_id, kind, amount, created_at) VALUES ('{Guid.CreateVersion7()}', '{userId}', 'welcome_bonus', 0, now())"));
        var unknown = await Assert.ThrowsAsync<PostgresException>(() => Execute(
            $"INSERT INTO credit_entries (id, user_id, kind, amount, created_at) VALUES ('{Guid.CreateVersion7()}', '{userId}', 'gift', 5, now())"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, zero.SqlState);
        Assert.Equal(PostgresErrorCodes.CheckViolation, unknown.SqlState);
    }

    [Fact]
    public async Task R3_Cameroon_offers_5_welcome_credits_by_default()
    {
        Assert.Equal(5, await Scalar<int>("SELECT welcome_bonus_credits FROM billing_countries WHERE country_code = 'CM'"));
    }

    // --- Mise en place ---

    private async Task<Guid> Register(string phone)
    {
        var id = Guid.CreateVersion7();
        var user = User.RegisterWithPhone(
            id, PhoneNumber.FromE164(phone), Fingerprint, "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Now), null, Now);
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(new SaveUserCommand(user), TestContext.Current.CancellationToken);
        return id;
    }

    private async Task Relay() => await _services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private sealed record SaveUserCommand(User User) : ICommand<int>;

    private sealed class SaveUserHandler(IUserRepository users) : ICommandHandler<SaveUserCommand, int>
    {
        public async Task<int> Handle(SaveUserCommand command, CancellationToken cancellationToken)
        {
            await users.Save(command.User, cancellationToken);
            return 0;
        }
    }
}