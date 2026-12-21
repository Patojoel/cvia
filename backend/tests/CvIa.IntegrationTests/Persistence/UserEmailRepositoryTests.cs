using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-008 et UC-009 sur le vrai PostgreSQL : index unique partiel, lien remplacé, lien épuisé.</summary>
public sealed class UserEmailRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumberFingerprint Fingerprint = PhoneNumberFingerprint.FromBytes(Enumerable.Repeat((byte)7, 32).ToArray());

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
            .AddScoped<ICommandHandler<SaveCommand, int>, SaveHandler>()
            .AddScoped<ICommandHandler<EditCommand, int>, EditHandler>()
            .AddScoped<ICommandHandler<EditByTokenCommand, Guid>, EditByTokenHandler>()
            .AddScoped<ICommandHandler<TakenCommand, bool>, TakenHandler>()
            .BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task An_address_pending_on_two_accounts_is_allowed_and_is_not_taken()
    {
        var first = await NewAccount("+237611111111");
        var second = await NewAccount("+237622222222");

        await Dispatch(new EditCommand(first, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(1), Now)));
        await Dispatch(new EditCommand(second, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(2), Now)));

        Assert.Equal(2, await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE email = 'awa@mail.cm' AND verified_at IS NULL"));
        Assert.False(await Dispatch(new TakenCommand("awa@mail.cm")));
    }

    [Fact]
    public async Task A_verified_address_is_taken_and_a_second_verification_of_it_is_EMAIL_TAKEN_from_the_partial_unique_index()
    {
        var first = await NewAccount("+237611111111");
        var second = await NewAccount("+237622222222");
        await Dispatch(new EditCommand(first, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(1), Now)));
        await Dispatch(new EditCommand(second, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(2), Now)));
        await Dispatch(new EditByTokenCommand(Hash(1), user => user.ConfirmEmail(Now.AddMinutes(1))));
        Assert.True(await Dispatch(new TakenCommand("awa@mail.cm")));

        var refusal = await Assert.ThrowsAsync<EmailTaken>(() =>
            Dispatch(new EditByTokenCommand(Hash(2), user => user.ConfirmEmail(Now.AddMinutes(2)))));

        Assert.Equal("EMAIL_TAKEN", refusal.Code);
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_emails WHERE verified_at IS NOT NULL"));
        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
    }

    [Fact]
    public async Task Adding_again_replaces_the_row_and_only_the_last_link_finds_the_account()
    {
        var id = await NewAccount("+237611111111");
        await Dispatch(new EditCommand(id, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(1), Now)));

        await Dispatch(new EditCommand(id, user => user.RequestEmailConfirmation("awa@gmail.com", Hash(2), Now.AddMinutes(5))));

        Assert.Equal(1, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
        Assert.Equal("awa@gmail.com", await Scalar<string>("SELECT email FROM user_emails"));
        await Assert.ThrowsAsync<EmailLinkInvalid>(() => Dispatch(new EditByTokenCommand(Hash(1), _ => { })));
        Assert.Equal(id, await Dispatch(new EditByTokenCommand(Hash(2), _ => { })));
    }

    [Fact]
    public async Task A_confirmation_verifies_the_address_deletes_the_link_and_bumps_the_version()
    {
        var id = await NewAccount("+237611111111");
        await Dispatch(new EditCommand(id, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(1), Now)));
        var versionBefore = await Scalar<int>("SELECT version FROM users");

        await Dispatch(new EditByTokenCommand(Hash(1), user => user.ConfirmEmail(Now.AddHours(1))));

        Assert.Equal(Now.AddHours(1).UtcDateTime, await Scalar<DateTime>("SELECT verified_at FROM user_emails"));
        Assert.Equal(0, await Scalar<int>("SELECT count(*)::int FROM user_email_confirmations"));
        Assert.Equal(versionBefore + 1, await Scalar<int>("SELECT version FROM users"));
        await Assert.ThrowsAsync<EmailLinkInvalid>(() => Dispatch(new EditByTokenCommand(Hash(1), _ => { })));
    }

    [Fact]
    public async Task Only_the_hash_of_the_token_is_stored_and_an_unknown_hash_is_EMAIL_LINK_INVALID()
    {
        var id = await NewAccount("+237611111111");
        await Dispatch(new EditCommand(id, user => user.RequestEmailConfirmation("awa@mail.cm", Hash(1), Now)));

        Assert.Equal(32, await Scalar<int>("SELECT length(token_hash) FROM user_email_confirmations"));
        await Assert.ThrowsAsync<EmailLinkInvalid>(() => Dispatch(new EditByTokenCommand(Hash(9), _ => { })));
    }

    [Fact]
    public async Task A_request_that_changes_nothing_writes_nothing()
    {
        var id = await NewAccount("+237611111111");

        await Dispatch(new EditCommand(id, _ => { }));

        Assert.Equal(0, await Scalar<int>("SELECT version FROM users"));
    }

    private static byte[] Hash(byte seed) => Enumerable.Repeat(seed, 32).ToArray();

    private async Task<Guid> NewAccount(string phone)
    {
        var id = Guid.CreateVersion7();
        var user = User.RegisterWithPhone(
            id, PhoneNumber.FromE164(phone), Fingerprint, "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Now), null, Now);
        await Dispatch(new SaveCommand(user));
        return id;
    }

    private async Task<T> Dispatch<T>(ICommand<T> command)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private sealed record SaveCommand(User User) : ICommand<int>;

    private sealed class SaveHandler(IUserRepository users) : ICommandHandler<SaveCommand, int>
    {
        public async Task<int> Handle(SaveCommand command, CancellationToken cancellationToken)
        {
            await users.Save(command.User, cancellationToken);
            return 0;
        }
    }

    private sealed record EditCommand(Guid UserId, Action<User> Edit) : ICommand<int>;

    private sealed class EditHandler(IUserRepository users) : ICommandHandler<EditCommand, int>
    {
        public async Task<int> Handle(EditCommand command, CancellationToken cancellationToken)
        {
            var user = await users.Get(command.UserId, cancellationToken);
            command.Edit(user);
            await users.Save(user, cancellationToken);
            return 0;
        }
    }

    private sealed record EditByTokenCommand(byte[] Hash, Action<User> Edit) : ICommand<Guid>;

    private sealed class EditByTokenHandler(IUserRepository users) : ICommandHandler<EditByTokenCommand, Guid>
    {
        public async Task<Guid> Handle(EditByTokenCommand command, CancellationToken cancellationToken)
        {
            var user = await users.GetByEmailConfirmation(command.Hash, cancellationToken);
            command.Edit(user);
            await users.Save(user, cancellationToken);
            return user.Id;
        }
    }

    private sealed record TakenCommand(string Email) : ICommand<bool>;

    private sealed class TakenHandler(IUserRepository users) : ICommandHandler<TakenCommand, bool>
    {
        public Task<bool> Handle(TakenCommand command, CancellationToken cancellationToken) =>
            users.EmailIsTaken(command.Email, cancellationToken);
    }
}