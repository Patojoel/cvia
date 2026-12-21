using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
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
            .AddScoped<ICommandHandler<EditSessionCommand, bool>, EditSessionHandler>()
            .AddScoped<ICommandHandler<FindGoogleUserCommand, Guid?>, FindGoogleUserHandler>()
            .AddScoped<ICommandHandler<EmailIsTakenCommand, bool>, EmailIsTakenHandler>()
            .AddScoped<ICommandHandler<ChangeLanguageCommand, bool>, ChangeLanguageHandler>()
            .AddScoped<ICommandHandler<AddPhoneCommand, bool>, AddPhoneHandler>()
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

    // --- UC-005 / UC-006 : relire et réécrire une session ---

    [Fact]
    public async Task A_session_is_found_by_any_of_its_token_hashes_and_never_by_an_unknown_one()
    {
        var (userId, first) = await OpenSession();
        await Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(6), Now.AddHours(1), Policy));

        Assert.True(await Edit(first, _ => { }));
        Assert.True(await Edit(Hash(6), _ => { }));
        Assert.False(await Edit(Hash(99), _ => { }));
        Assert.Equal(userId, await Scalar<Guid>("SELECT user_id FROM sessions"));
    }

    [Fact]
    public async Task A_renewal_inserts_a_step_its_end_and_a_token_and_raises_the_version_by_one()
    {
        var (_, first) = await OpenSession();

        await Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(6), Now.AddHours(1), Policy));

        Assert.Equal(2, await Count("session_states"));
        Assert.Equal(2, await Count("session_completed_steps"));
        Assert.Equal(2, await Count("session_refresh_tokens"));
        Assert.Equal(1, await Scalar<int>("SELECT version FROM sessions"));
        Assert.Equal("renewed", await Scalar<string>("SELECT step FROM session_states ORDER BY requested_at DESC LIMIT 1"));
    }

    [Fact]
    public async Task A_renewed_session_remembers_only_what_the_database_says_the_old_token_is_the_previous_one()
    {
        var (_, first) = await OpenSession();
        await Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(6), Now.AddHours(1), Policy));

        // Rechargée depuis la base : le jeton d'origine est « précédent », donc accepté dans la grâce et refusé après.
        Assert.True(await Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(7), Now.AddHours(1).AddSeconds(59), Policy)));
        await Assert.ThrowsAsync<RefreshTokenReused>(() =>
            Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(8), Now.AddHours(1).AddSeconds(59 + 61), Policy)));
        Assert.Equal("revoked", await Scalar<string>("SELECT step FROM session_states ORDER BY requested_at DESC, id DESC LIMIT 1"));
    }

    [Fact]
    public async Task A_logged_out_session_is_ended_once_and_stays_ended_when_reloaded()
    {
        var (_, first) = await OpenSession();

        Assert.True(await Edit(first, s => Assert.True(s.LogOut(Guid.CreateVersion7(), Now.AddMinutes(1)))));
        await Assert.ThrowsAsync<SessionEnded>(() =>
            Edit(first, s => s.Renew(first, Guid.CreateVersion7(), Hash(6), Now.AddMinutes(2), Policy)));

        Assert.Equal(2, await Count("session_states"));
    }

    [Fact]
    public async Task Two_renewals_started_from_the_same_version_cannot_both_win_the_second_is_a_concurrency_conflict()
    {
        var (_, first) = await OpenSession();
        var meeting = new TaskCompletionSource();
        var arrived = 0;
        void Meet()
        {
            if (Interlocked.Increment(ref arrived) == 2)
            {
                meeting.SetResult();
            }
        }

        async Task<bool> Renew(byte[] newHash) =>
            await Dispatch(new EditSessionCommand(first, s => s.Renew(first, Guid.CreateVersion7(), newHash, Now.AddHours(1), Policy), Meet, meeting.Task));

        var outcomes = await Task.WhenAll(
            Renew(Hash(6)).ContinueWith(t => t.Exception?.GetBaseException(), TaskScheduler.Default),
            Renew(Hash(7)).ContinueWith(t => t.Exception?.GetBaseException(), TaskScheduler.Default));

        Assert.Single(outcomes, e => e is null);
        Assert.Single(outcomes, e => e is ConcurrencyConflictError);
        Assert.Equal(2, await Count("session_refresh_tokens"));
        Assert.Equal(1, await Scalar<int>("SELECT version FROM sessions"));
    }

    // --- UC-004 : compte Google ---

    private static User RegisterGoogle(Guid id, string googleId = "google-sub-1", string email = "awa@gmail.com") =>
        User.RegisterWithGoogle(id, new GoogleIdentity(googleId, email, true), "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Now), "AWA123", Now);

    [Fact]
    public async Task A_google_account_is_inserted_without_a_number_with_its_email_its_google_id_and_one_event_in_the_outbox()
    {
        var id = Guid.CreateVersion7();

        await Dispatch(new SaveUserCommand(RegisterGoogle(id)));

        Assert.Null(await Dispatch(new FindUserCommand(Phone)));
        Assert.Equal(id, await Dispatch(new FindGoogleUserCommand("google-sub-1")));
        Assert.True(await Dispatch(new EmailIsTakenCommand("awa@gmail.com")));
        Assert.Equal(DBNull.Value, await Scalar<object>("SELECT phone_number FROM users"));
        Assert.Equal(1, await Count("user_emails"));
        Assert.Equal(1, await Count("user_google_identities"));
        Assert.Equal(1, await Count("outbox_messages"));
        Assert.Equal("identity.user_registered", await Scalar<string>("SELECT type FROM outbox_messages"));
    }

    [Fact]
    public async Task An_unknown_google_id_and_a_free_email_find_nothing()
    {
        Assert.Null(await Dispatch(new FindGoogleUserCommand("nobody")));
        Assert.False(await Dispatch(new EmailIsTakenCommand("free@gmail.com")));
    }

    [Fact]
    public async Task A_google_id_that_is_already_linked_is_a_conflict_and_leaves_no_second_account()
    {
        await Dispatch(new SaveUserCommand(RegisterGoogle(Guid.CreateVersion7())));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() =>
            Dispatch(new SaveUserCommand(RegisterGoogle(Guid.CreateVersion7(), email: "other@gmail.com"))));

        Assert.Equal(1, await Count("users"));
        Assert.Equal(1, await Count("outbox_messages"));
    }

    [Fact]
    public async Task A_verified_email_that_is_already_used_is_EMAIL_TAKEN_even_when_the_google_id_differs()
    {
        await Dispatch(new SaveUserCommand(RegisterGoogle(Guid.CreateVersion7())));

        await Assert.ThrowsAsync<EmailTaken>(() =>
            Dispatch(new SaveUserCommand(RegisterGoogle(Guid.CreateVersion7(), googleId: "google-sub-2"))));

        Assert.Equal(1, await Count("users"));
    }

    // --- UC-012 : ajouter un numéro à un compte Google ---

    [Fact]
    public async Task Adding_a_number_writes_it_raises_the_version_by_one_and_puts_PhoneNumberVerified_in_the_outbox()
    {
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(RegisterGoogle(id)));

        Assert.True(await Dispatch(new AddPhoneCommand(id, Phone)));

        Assert.Equal(Phone.Value, await Scalar<string>("SELECT phone_number FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT version FROM users"));
        Assert.Equal("CM", await Scalar<string>("SELECT country_code FROM users"));
        Assert.Equal(id, await Dispatch(new FindUserCommand(Phone)));
        Assert.Equal(1, await Scalar<long>("SELECT count(*) FROM outbox_messages WHERE type = 'identity.phone_number_verified'"));
    }

    [Fact]
    public async Task A_number_already_held_by_another_account_is_a_generic_conflict_and_leaves_no_event_behind()
    {
        await Dispatch(new SaveUserCommand(Register(Guid.CreateVersion7(), Phone)));
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(RegisterGoogle(id)));
        var outbox = await Count("outbox_messages");

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() => Dispatch(new AddPhoneCommand(id, Phone)));

        Assert.Equal(DBNull.Value, await Scalar<object>($"SELECT phone_number FROM users WHERE id = '{id}'"));
        Assert.Equal(outbox, await Count("outbox_messages"));
    }

    // --- UC-007a : changer la langue d'un compte existant ---

    [Fact]
    public async Task A_language_change_updates_the_language_and_raises_the_version_by_one_and_touches_no_other_table()
    {
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(id, Phone)));
        var outbox = await Count("outbox_messages");

        Assert.True(await Dispatch(new ChangeLanguageCommand(id, UiLanguage.En)));

        Assert.Equal("en", await Scalar<string>("SELECT ui_language FROM users"));
        Assert.Equal(1, await Scalar<int>("SELECT version FROM users"));
        Assert.Equal(Phone.Value, await Scalar<string>("SELECT phone_number FROM users"));
        Assert.Equal(outbox, await Count("outbox_messages"));
        Assert.Equal(1, await Count("user_registrations"));
    }

    [Fact]
    public async Task Choosing_the_active_language_writes_nothing_and_leaves_the_version_alone()
    {
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(id, Phone)));

        Assert.False(await Dispatch(new ChangeLanguageCommand(id, UiLanguage.Fr)));

        Assert.Equal("fr", await Scalar<string>("SELECT ui_language FROM users"));
        Assert.Equal(0, await Scalar<int>("SELECT version FROM users"));
    }

    [Fact]
    public async Task An_unknown_account_is_not_found()
    {
        await Assert.ThrowsAsync<UserNotFound>(() => Dispatch(new ChangeLanguageCommand(Guid.CreateVersion7(), UiLanguage.En)));
    }

    [Fact]
    public async Task Two_language_changes_started_from_the_same_version_cannot_both_win_the_second_is_a_concurrency_conflict()
    {
        var id = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(id, Phone)));
        var meeting = new TaskCompletionSource();
        var arrived = 0;
        void Meet()
        {
            if (Interlocked.Increment(ref arrived) == 2)
            {
                meeting.SetResult();
            }
        }

        var outcomes = await Task.WhenAll(
            Dispatch(new ChangeLanguageCommand(id, UiLanguage.En, Meet, meeting.Task)).ContinueWith(t => t.Exception?.GetBaseException(), TaskScheduler.Default),
            Dispatch(new ChangeLanguageCommand(id, UiLanguage.En, Meet, meeting.Task)).ContinueWith(t => t.Exception?.GetBaseException(), TaskScheduler.Default));

        Assert.Single(outcomes, e => e is null);
        Assert.Single(outcomes, e => e is ConcurrencyConflictError);
        Assert.Equal(1, await Scalar<int>("SELECT version FROM users"));
    }

    private static byte[] Hash(byte seed) => Enumerable.Repeat(seed, 32).ToArray();

    private async Task<(Guid UserId, byte[] Hash)> OpenSession()
    {
        var userId = Guid.CreateVersion7();
        await Dispatch(new SaveUserCommand(Register(userId, Phone)));
        var hash = Hash(5);
        await Dispatch(new SaveSessionCommand(Session.Open(Guid.CreateVersion7(), userId, Guid.CreateVersion7(), hash, Now, Policy)));
        return (userId, hash);
    }

    private Task<bool> Edit(byte[] hash, Action<Session> edit) => Dispatch(new EditSessionCommand(hash, edit));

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

    private sealed record EditSessionCommand(byte[] Hash, Action<Session> Edit, Action? Loaded = null, Task? Meeting = null) : ICommand<bool>;

    private sealed class EditSessionHandler(ISessionRepository sessions) : ICommandHandler<EditSessionCommand, bool>
    {
        public async Task<bool> Handle(EditSessionCommand command, CancellationToken cancellationToken)
        {
            var session = await sessions.FindByRefreshTokenHash(command.Hash, cancellationToken);
            if (session is null)
            {
                return false;
            }

            command.Loaded?.Invoke();
            if (command.Meeting is not null)
            {
                await command.Meeting;
            }

            try
            {
                command.Edit(session);
            }
            catch (DomainError refusal) when (refusal is IRecordedRefusal)
            {
                await sessions.Save(session, cancellationToken);
                throw;
            }

            await sessions.Save(session, cancellationToken);
            return true;
        }
    }

    private sealed record ChangeLanguageCommand(Guid UserId, UiLanguage Language, Action? Loaded = null, Task? Meeting = null) : ICommand<bool>;

    private sealed class ChangeLanguageHandler(IUserRepository users) : ICommandHandler<ChangeLanguageCommand, bool>
    {
        public async Task<bool> Handle(ChangeLanguageCommand command, CancellationToken cancellationToken)
        {
            var user = await users.Get(command.UserId, cancellationToken);
            command.Loaded?.Invoke();
            if (command.Meeting is not null)
            {
                await command.Meeting;
            }

            var isChanged = user.ChangeUiLanguage(command.Language);
            await users.Save(user, cancellationToken);
            return isChanged;
        }
    }

    private sealed record AddPhoneCommand(Guid UserId, PhoneNumber Phone) : ICommand<bool>;

    private sealed class AddPhoneHandler(IUserRepository users) : ICommandHandler<AddPhoneCommand, bool>
    {
        public async Task<bool> Handle(AddPhoneCommand command, CancellationToken cancellationToken)
        {
            var user = await users.Get(command.UserId, cancellationToken);
            var isAdded = user.AddVerifiedPhoneNumber(command.Phone, Fingerprint, Now);
            await users.Save(user, cancellationToken);
            return isAdded;
        }
    }

    private sealed record FindGoogleUserCommand(string GoogleId) : ICommand<Guid?>;

    private sealed class FindGoogleUserHandler(IUserRepository users) : ICommandHandler<FindGoogleUserCommand, Guid?>
    {
        public async Task<Guid?> Handle(FindGoogleUserCommand command, CancellationToken cancellationToken) =>
            (await users.FindByGoogleId(command.GoogleId, cancellationToken))?.Id;
    }

    private sealed record EmailIsTakenCommand(string Email) : ICommand<bool>;

    private sealed class EmailIsTakenHandler(IUserRepository users) : ICommandHandler<EmailIsTakenCommand, bool>
    {
        public Task<bool> Handle(EmailIsTakenCommand command, CancellationToken cancellationToken) =>
            users.EmailIsTaken(command.Email, cancellationToken);
    }

    private sealed record FindUserCommand(PhoneNumber Phone) : ICommand<Guid?>;

    private sealed class FindUserHandler(IUserRepository users) : ICommandHandler<FindUserCommand, Guid?>
    {
        public async Task<Guid?> Handle(FindUserCommand command, CancellationToken cancellationToken) =>
            (await users.FindByPhone(command.Phone, cancellationToken))?.Id;
    }
}