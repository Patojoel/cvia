using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

public sealed class UserAndSessionRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumber Phone = PhoneNumber.FromE164("+237612345678");
    private static readonly PhoneNumberFingerprint Fingerprint = PhoneNumberFingerprint.FromBytes(Enumerable.Repeat((byte)7, 32).ToArray());
    private static readonly SessionPolicy Policy = new(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60));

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
            .AddScoped<ICommandHandler<SaveUserCommand, int>, SaveUserHandler>()
            .AddScoped<ICommandHandler<SaveSessionCommand, int>, SaveSessionHandler>()
            .AddScoped<ICommandHandler<FindUserCommand, Guid?>, FindUserHandler>()
            .BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task A_new_account_is_inserted_with_its_registration_and_its_two_events_in_the_outbox()
    {
        var id = Guid.CreateVersion7();

        await Dispatch(new SaveUserCommand(Register(id, Phone)));

        Assert.Equal(1, await Count("users"));
        Assert.Equal("AWA123", await Scalar<string>("SELECT referral_code FROM user_registrations"));
        Assert.Equal(2, await Count("outbox_messages"));
        Assert.Equal(id, await Dispatch(new FindUserCommand(Phone)));
    }

    [Fact]
    public async Task A_phone_number_that_is_already_registered_is_a_conflict_and_leaves_no_event_behind()
    {
        await Dispatch(new SaveUserCommand(Register(Guid.CreateVersion7(), Phone)));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() => Dispatch(new SaveUserCommand(Register(Guid.CreateVersion7(), Phone))));

        Assert.Equal(1, await Count("users"));
        Assert.Equal(2, await Count("outbox_messages"));
    }

    [Fact]
    public async Task A_user_id_that_is_already_taken_is_a_conflict()
    {
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(id, Phone)));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() =>
            Dispatch(new SaveUserCommand(Register(id, PhoneNumber.FromE164("+237699999999")))));
    }

    [Fact]
    public async Task An_unknown_phone_number_finds_no_account()
    {
        Assert.Null(await Dispatch(new FindUserCommand(Phone)));
    }

    [Fact]
    public async Task An_opened_session_is_inserted_with_its_step_its_end_and_its_first_token_hash()
    {
        var userId = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(userId, Phone)));
        var stateId = Guid.CreateVersion7();

        await Dispatch(new SaveSessionCommand(Session.Open(Guid.CreateVersion7(), userId, stateId, Enumerable.Repeat((byte)5, 32).ToArray(), Now, Policy)));

        Assert.Equal(1, await Count("sessions"));
        Assert.Equal("opened", await Scalar<string>("SELECT step FROM session_states"));
        Assert.Equal("done", await Scalar<string>("SELECT outcome FROM session_completed_steps"));
        Assert.Equal(stateId, await Scalar<Guid>("SELECT state_id FROM session_refresh_tokens"));
    }

    [Fact]
    public async Task Two_sessions_can_never_share_a_refresh_token_hash()
    {
        var userId = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(userId, Phone)));
        var hash = Enumerable.Repeat((byte)5, 32).ToArray();
        await Dispatch(new SaveSessionCommand(Session.Open(Guid.CreateVersion7(), userId, Guid.CreateVersion7(), hash, Now, Policy)));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() =>
            Dispatch(new SaveSessionCommand(Session.Open(Guid.CreateVersion7(), userId, Guid.CreateVersion7(), hash, Now, Policy))));
    }

    [Fact]
    public async Task A_session_of_an_unknown_user_is_refused_by_the_foreign_key()
    {
        await Assert.ThrowsAnyAsync<Exception>(() =>
            Dispatch(new SaveSessionCommand(Session.Open(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), [1], Now, Policy))));
    }

    // --- Mise en place ---

    private static User Register(Guid id, PhoneNumber phone) =>
        User.RegisterWithPhone(id, phone, Fingerprint, "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Now), "AWA123", Now);

    private async Task<T> Dispatch<T>(ICommand<T> command)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task<int> Count(string table) => await Scalar<int>($"SELECT count(*)::int FROM {table}");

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

    private sealed record SaveSessionCommand(Session Session) : ICommand<int>;

    private sealed class SaveSessionHandler(ISessionRepository sessions) : ICommandHandler<SaveSessionCommand, int>
    {
        public async Task<int> Handle(SaveSessionCommand command, CancellationToken cancellationToken)
        {
            await sessions.Save(command.Session, cancellationToken);
            return 0;
        }
    }

    private sealed record FindUserCommand(PhoneNumber Phone) : ICommand<Guid?>;

    private sealed class FindUserHandler(IUserRepository users) : ICommandHandler<FindUserCommand, Guid?>
    {
        public async Task<Guid?> Handle(FindUserCommand command, CancellationToken cancellationToken) =>
            (await users.FindByPhone(command.Phone, cancellationToken))?.Id;
    }
}