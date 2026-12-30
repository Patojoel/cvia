using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

public sealed class OneTimeCodeRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset T10 = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumberFingerprint Phone = PhoneNumberFingerprint.FromBytes(Enumerable.Repeat((byte)7, 32).ToArray());
    private static readonly PhoneNumberFingerprint OtherPhone = PhoneNumberFingerprint.FromBytes(Enumerable.Repeat((byte)9, 32).ToArray());
    private static readonly DeviceId DeviceA = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1"));
    private static readonly DeviceId DeviceB = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000b2"));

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
            .AddScoped<ICommandHandler<SaveCodeCommand, int>, SaveCodeHandler>()
            .AddScoped<ICommandHandler<LoadHistoryCommand, OneTimeCodeHistory>, LoadHistoryHandler>()
            .AddScoped<ICommandHandler<LoadLatestCommand, OneTimeCodeContext?>, LoadLatestHandler>()
            .BuildServiceProvider();
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task A_saved_code_keeps_its_hashes_dates_device_and_context()
    {
        var id = Guid.CreateVersion7();

        await Save(Code(id, Phone, DeviceA, T10, hash: [1, 2, 3]));

        await using var connection = await Open();
        var row = await ReadOne(connection, $"""
            SELECT c.phone_fingerprint = '\x{Convert.ToHexString(Phone.ToBytes())}'::bytea, c.code_hash = '\x010203'::bytea, c.device_id::text, c.sent_at, c.expires_at, c.version,
                   x.country_code, x.channel, x.ui_language, x.terms_version
            FROM one_time_codes c JOIN one_time_code_contexts x ON x.one_time_code_id = c.id WHERE c.id = '{id}'
            """);
        Assert.Equal([true, true, DeviceA.Value.ToString(), T10.UtcDateTime, T10.AddSeconds(300).UtcDateTime, 0, "CM", "sms", "fr", "2026-12-20"],
            row.Select(v => v is DateTime d ? d.ToUniversalTime() : v));
    }

    [Fact]
    public async Task UC012_an_add_code_keeps_the_account_that_asked_for_it_and_a_sign_in_code_keeps_none()
    {
        var account = Guid.CreateVersion7();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{account}', 'CM', 'fr', NULL, 0)");
        var addCode = Guid.CreateVersion7();
        var signInCode = Guid.CreateVersion7();

        await Save(Code(addCode, Phone, DeviceA, T10, requestedBy: account));
        await Save(Code(signInCode, OtherPhone, DeviceA, T10));

        Assert.Equal(account, (await Dispatch(new LoadLatestCommand(Phone)))!.RequestedBy);
        Assert.Null((await Dispatch(new LoadLatestCommand(OtherPhone)))!.RequestedBy);
        await using var connection = await Open();
        Assert.Equal([account.ToString()], await ReadOne(connection, $"SELECT requested_by_user_id::text FROM one_time_code_contexts WHERE one_time_code_id = '{addCode}'"));
    }

    [Fact]
    public async Task UC012_an_add_code_for_an_unknown_account_is_refused_by_the_foreign_key()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10, requestedBy: Guid.CreateVersion7())));
    }

    [Fact]
    public async Task A_code_id_that_is_already_taken_is_a_conflict()
    {
        var id = Guid.CreateVersion7();
        await Save(Code(id, Phone, DeviceA, T10));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() => Save(Code(id, OtherPhone, DeviceB, T10)));
    }

    [Fact]
    public async Task The_history_holds_the_codes_of_the_window_and_the_latest_even_when_older()
    {
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10.AddHours(-5)));
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10.AddMinutes(-30)));
        await Save(Code(Guid.CreateVersion7(), OtherPhone, DeviceA, T10.AddMinutes(-10)));

        var history = await LoadHistory(Phone, DeviceA, since: T10.AddHours(-1));

        Assert.Equal([T10.AddMinutes(-30)], history.OfNumber.Select(c => c.SentAt));
        Assert.Equal([T10.AddMinutes(-30), T10.AddMinutes(-10)], history.SentToDevice.Order());
    }

    [Fact]
    public async Task When_every_code_is_older_than_the_window_only_the_latest_stays_in_the_history()
    {
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10.AddHours(-6)));
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10.AddHours(-5)));

        var history = await LoadHistory(Phone, DeviceA, since: T10.AddHours(-1));

        Assert.Equal([T10.AddHours(-5)], history.OfNumber.Select(c => c.SentAt));
        Assert.Empty(history.SentToDevice);
    }

    [Fact]
    public async Task The_history_of_a_device_does_not_include_the_codes_of_another_device()
    {
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceB, T10.AddMinutes(-5)));

        var history = await LoadHistory(Phone, DeviceA, since: T10.AddHours(-1));

        Assert.Empty(history.SentToDevice);
        Assert.Single(history.OfNumber);
    }

    [Fact]
    public async Task The_history_carries_the_rejections_of_the_latest_code_only()
    {
        var older = Guid.CreateVersion7();
        var latest = Guid.CreateVersion7();
        await Save(Code(older, Phone, DeviceA, T10.AddMinutes(-20)));
        await Save(Code(latest, Phone, DeviceA, T10.AddMinutes(-10)));
        await InsertStep(older, "rejected", T10.AddMinutes(-19));
        await InsertStep(latest, "rejected", T10.AddMinutes(-9));
        await InsertStep(latest, "rejected", T10.AddMinutes(-8));
        await InsertStep(latest, "confirmed", T10.AddMinutes(-7));

        var history = await LoadHistory(Phone, DeviceA, since: T10.AddHours(-1));

        var byAge = history.OfNumber.OrderBy(c => c.SentAt).ToList();
        Assert.Empty(byAge[0].RejectedAt);
        Assert.Equal([T10.AddMinutes(-9), T10.AddMinutes(-8)], byAge[1].RejectedAt.Order());
    }

    [Fact]
    public async Task Loading_the_history_holds_a_lock_per_number_until_the_transaction_ends()
    {
        var ct = TestContext.Current.CancellationToken;
        var holding = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var first = Dispatch(new LoadHistoryCommand(Phone, DeviceA, T10, Holding: holding, Until: release.Task));
        await holding.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);

        var otherNumber = Dispatch(new LoadHistoryCommand(OtherPhone, DeviceA, T10));
        Assert.Same(otherNumber, await Task.WhenAny(otherNumber, Task.Delay(3000, ct)));

        var sameNumber = Dispatch(new LoadHistoryCommand(Phone, DeviceB, T10));
        Assert.NotSame(sameNumber, await Task.WhenAny(sameNumber, Task.Delay(500, ct)));

        release.SetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(10), ct);
        await sameNumber.WaitAsync(TimeSpan.FromSeconds(10), ct);
    }

    [Fact]
    public async Task An_intention_is_completed_only_once()
    {
        var code = Guid.CreateVersion7();
        await Save(Code(code, Phone, DeviceA, T10));
        var state = await InsertState(code);
        await InsertCompletedStep(state, code, "rejected", T10);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertCompletedStep(state, code, "confirmed", T10.AddSeconds(1)));

        Assert.Equal("23505", error.SqlState);
    }

    [Fact]
    public async Task A_completed_step_must_be_confirmed_or_rejected()
    {
        var code = Guid.CreateVersion7();
        await Save(Code(code, Phone, DeviceA, T10));
        var state = await InsertState(code);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertCompletedStep(state, code, "maybe", T10));

        Assert.Equal("23514", error.SqlState);
    }

    [Fact]
    public async Task UC111_the_history_names_the_devices_that_entered_a_right_code_for_this_number()
    {
        var confirmed = Guid.CreateVersion7();
        await Save(Code(confirmed, Phone, DeviceA, T10));
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceB, T10.AddMinutes(2)));
        var rightCode = await InsertState(confirmed);
        await Execute($"INSERT INTO one_time_code_completed_steps VALUES ('{rightCode}', '{confirmed}', 'verified', 'confirmed', now())");

        var history = await LoadHistory(Phone, DeviceB, T10.AddHours(-24));
        var other = await LoadHistory(OtherPhone, DeviceA, T10.AddHours(-24));

        Assert.Equal([DeviceA], history.ConfirmedDevices!.Select(c => c.Device));
        Assert.Empty(other.ConfirmedDevices!);
    }

    [Fact]
    public async Task UC111_a_code_that_never_left_is_removed_with_its_context()
    {
        var id = Guid.CreateVersion7();
        await Save(Code(id, Phone, DeviceA, T10));
        await using var scope = _services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IOneTimeCodeRepository>().Withdraw(id, TestContext.Current.CancellationToken);

        await using var connection = await Open();
        Assert.Equal([0L, 0L], await ReadOne(connection,
            $"SELECT (SELECT count(*) FROM one_time_codes WHERE id = '{id}'), (SELECT count(*) FROM one_time_code_contexts WHERE one_time_code_id = '{id}')"));
    }

    [Theory]
    [InlineData("rejected")]
    [InlineData("confirmed")]
    public async Task UC111_R3_a_code_somebody_already_tried_is_not_removed(string outcome)
    {
        var id = Guid.CreateVersion7();
        await Save(Code(id, Phone, DeviceA, T10));
        var state = await InsertState(id);
        await InsertCompletedStep(state, id, outcome, T10.AddSeconds(2));
        await using var scope = _services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IOneTimeCodeRepository>().Withdraw(id, TestContext.Current.CancellationToken);

        await using var connection = await Open();
        Assert.Equal([1L, 1L], await ReadOne(connection,
            $"SELECT (SELECT count(*) FROM one_time_codes WHERE id = '{id}'), (SELECT count(*) FROM one_time_code_completed_steps WHERE one_time_code_id = '{id}')"));
    }

    [Fact]
    public async Task UC111_R4_the_budget_counts_the_codes_of_one_country_since_a_date()
    {
        await Save(Code(Guid.CreateVersion7(), Phone, DeviceA, T10));
        await Save(Code(Guid.CreateVersion7(), OtherPhone, DeviceB, T10.AddHours(1)));
        await using var scope = _services.CreateAsyncScope();
        var codes = scope.ServiceProvider.GetRequiredService<IOneTimeCodeRepository>();
        var ct = TestContext.Current.CancellationToken;

        Assert.Equal(T10.AddHours(1), await codes.FindNthLatestSend("CM", T10.AddDays(-1), 1, ct));
        Assert.Equal(T10, await codes.FindNthLatestSend("CM", T10.AddDays(-1), 2, ct));
        Assert.Null(await codes.FindNthLatestSend("CM", T10.AddDays(-1), 3, ct));
        Assert.Null(await codes.FindNthLatestSend("CM", T10, 2, ct));
        Assert.Null(await codes.FindNthLatestSend("CI", T10.AddDays(-1), 1, ct));
    }

    [Fact]
    public async Task UC111_R4_the_codes_of_the_last_day_are_found_by_an_index_on_their_date()
    {
        await using var connection = await Open();

        var index = await ReadOne(connection, "SELECT indexdef FROM pg_indexes WHERE indexname = 'ix_one_time_codes_sent'");

        Assert.EndsWith("(sent_at)", (string)index[0]!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_country_repository_finds_a_country_and_knows_when_there_is_none()
    {
        await using var scope = _services.CreateAsyncScope();
        var countries = scope.ServiceProvider.GetRequiredService<ICountryRepository>();
        var ct = TestContext.Current.CancellationToken;

        var cameroon = await countries.Find("CM", ct);
        var ivoryCoast = await countries.Find("CI", ct);

        Assert.Equal("+237612345678", cameroon!.ParsePhoneNumber("612345678").Value);
        Assert.Throws<Domain.Identity.Errors.OtpChannelUnavailable>(() => cameroon.EnsureChannel(OtpChannel.Sms));
        Assert.Throws<Domain.Identity.Errors.CountryNotAvailable>(ivoryCoast!.EnsureAvailable);
        Assert.Null(await countries.Find("ZZ", ct));
        Assert.Null(await countries.Find("cm", ct));
    }

    // --- Mise en place ---

    private static OneTimeCode Code(
        Guid id, PhoneNumberFingerprint phone, DeviceId device, DateTimeOffset sentAt, byte[]? hash = null, Guid? requestedBy = null) =>
        OneTimeCodeIssuance.Issue(OneTimeCodeHistory.Empty, Policy, sentAt, new NewOneTimeCode(
            id, phone, device, hash ?? [9, 9], new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", requestedBy)));

    private static readonly OtpPolicy Policy = new(
        TimeSpan.FromSeconds(300), TimeSpan.FromSeconds(60), TimeSpan.FromMinutes(60), 10, 5, 10, 3, TimeSpan.FromMinutes(15), TimeSpan.FromSeconds(60), 2000, 20);

    private async Task Save(OneTimeCode code)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(new SaveCodeCommand(code), TestContext.Current.CancellationToken);
    }

    private Task<OneTimeCodeHistory> LoadHistory(PhoneNumberFingerprint phone, DeviceId device, DateTimeOffset since) =>
        Dispatch(new LoadHistoryCommand(phone, device, since));

    private async Task<TResponse> Dispatch<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task<Guid> InsertState(Guid codeId)
    {
        var state = Guid.CreateVersion7();
        await Execute($"INSERT INTO one_time_code_states VALUES ('{state}', '{codeId}', 'verified', now(), '{DeviceA.Value}')");
        return state;
    }

    private Task InsertCompletedStep(Guid stateId, Guid codeId, string outcome, DateTimeOffset at) =>
        Execute($"INSERT INTO one_time_code_completed_steps VALUES ('{stateId}', '{codeId}', 'verified', '{outcome}', '{at:O}')");

    private async Task InsertStep(Guid codeId, string outcome, DateTimeOffset at) =>
        await InsertCompletedStep(await InsertState(codeId), codeId, outcome, at);

    private async Task Execute(string sql)
    {
        await using var connection = await Open();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<object>> ReadOne(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        await reader.ReadAsync(TestContext.Current.CancellationToken);
        return [.. Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i))];
    }

    private async Task<NpgsqlConnection> Open()
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private sealed record LoadHistoryCommand(
        PhoneNumberFingerprint Phone, DeviceId Device, DateTimeOffset Since, TaskCompletionSource? Holding = null, Task? Until = null)
        : ICommand<OneTimeCodeHistory>;

    private sealed class LoadHistoryHandler(IOneTimeCodeRepository codes) : ICommandHandler<LoadHistoryCommand, OneTimeCodeHistory>
    {
        public async Task<OneTimeCodeHistory> Handle(LoadHistoryCommand command, CancellationToken cancellationToken)
        {
            var history = await codes.LockAndLoadHistory(command.Phone, command.Device, command.Since, cancellationToken);
            command.Holding?.SetResult();
            if (command.Until is not null)
            {
                await command.Until;
            }

            return history;
        }
    }

    private sealed record LoadLatestCommand(PhoneNumberFingerprint Phone) : ICommand<OneTimeCodeContext?>;

    private sealed class LoadLatestHandler(IOneTimeCodeRepository codes) : ICommandHandler<LoadLatestCommand, OneTimeCodeContext?>
    {
        public async Task<OneTimeCodeContext?> Handle(LoadLatestCommand command, CancellationToken cancellationToken) =>
            (await codes.LockAndLoadLatest(command.Phone, cancellationToken))?.ToSnapshot().Context;
    }

    private sealed record SaveCodeCommand(OneTimeCode Code) : ICommand<int>;

    private sealed class SaveCodeHandler(IOneTimeCodeRepository codes) : ICommandHandler<SaveCodeCommand, int>
    {
        public async Task<int> Handle(SaveCodeCommand command, CancellationToken cancellationToken)
        {
            await codes.Save(command.Code, cancellationToken);
            return 0;
        }
    }
}