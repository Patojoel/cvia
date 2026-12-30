using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Infrastructure.Billing.Credits;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-024 et UC-025 sur PostgreSQL : la tâche d'échéance des crédits offerts, et les réservations d'une tâche (sans route, par le
/// dispatcher, comme le fera la tâche IA). Le solde se relit par <c>GET /me/credits</c>.
/// </summary>
public sealed class CreditLifecycleTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(
            connectionString,
            configureServices: services =>
            {
                services.RemoveAll<IOtpSender>();
                services.AddSingleton<IOtpSender>(_otp);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(_time);
                services.RemoveAll<IHostedService>();
            });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC024_S1_after_90_days_what_is_left_of_the_welcome_credits_expires_once()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();
        await Send(new ReserveCreditsCommand(userId, Guid.CreateVersion7(), 3));

        _time.Advance(TimeSpan.FromDays(90));
        var first = await Expire();
        var second = await Expire();

        Assert.Equal(1, first);
        Assert.Equal(0, second);
        var credits = await MyCredits(userId);
        Assert.Equal(0, credits.GetProperty("balance").GetInt32());
        Assert.Equal(0, credits.GetProperty("offered").GetInt32());
        Assert.Equal(["expiry:-2", "debit:-3", "welcome_bonus:5"], Entries(credits));
    }

    [Fact]
    public async Task UC024_S2_welcome_credits_not_yet_due_are_left_alone()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();

        _time.Advance(TimeSpan.FromDays(89));
        Assert.Equal(0, await Expire());

        Assert.Equal(5, (await MyCredits(userId)).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task UC024_S3_a_fully_spent_lot_is_marked_without_showing_an_empty_line()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();
        var reserved = await Send(new ReserveCreditsCommand(userId, Guid.CreateVersion7(), 5));
        _time.Advance(TimeSpan.FromMinutes(1));
        await Send(new DebitReservedCreditsCommand(userId, reserved.ReservationId));

        _time.Advance(TimeSpan.FromDays(91));
        Assert.Equal(1, await Expire());
        Assert.Equal(0, await Expire());

        Assert.Equal(["debit:-5", "welcome_bonus:5"], Entries(await MyCredits(userId)));
    }

    [Fact]
    public async Task UC025_S1_reserving_takes_the_credits_at_once_and_a_failure_gives_them_back_as_offered()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();
        var jobId = Guid.CreateVersion7();

        var reserved = await Send(new ReserveCreditsCommand(userId, jobId, 4));
        var again = await Send(new ReserveCreditsCommand(userId, jobId, 4));
        Assert.Equal(reserved.ReservationId, again.ReservationId);
        Assert.Equal(1, (await MyCredits(userId)).GetProperty("balance").GetInt32());

        _time.Advance(TimeSpan.FromMinutes(1));
        var refunded = await Send(new RefundReservedCreditsCommand(userId, reserved.ReservationId));
        var twice = await Send(new RefundReservedCreditsCommand(userId, reserved.ReservationId));

        Assert.True(refunded.IsRefunded);
        Assert.False(twice.IsRefunded);
        var credits = await MyCredits(userId);
        Assert.Equal(5, credits.GetProperty("balance").GetInt32());
        Assert.Equal(5, credits.GetProperty("offered").GetInt32());
        Assert.Equal(["refund:4", "debit:-4", "welcome_bonus:5"], Entries(credits));
    }

    [Fact]
    public async Task UC025_S2_a_reservation_beyond_the_balance_is_refused_and_writes_nothing()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();

        var error = await Assert.ThrowsAsync<InsufficientCredits>(() => Send(new ReserveCreditsCommand(userId, Guid.CreateVersion7(), 6)));

        Assert.Equal("INSUFFICIENT_CREDITS", error.Code);
        Assert.Equal(["welcome_bonus:5"], Entries(await MyCredits(userId)));
    }

    [Fact]
    public async Task UC025_S3_a_debited_reservation_cannot_be_refunded_and_another_account_cannot_touch_it()
    {
        var (_, userId) = await SignUpWithWelcomeCredits();
        var reserved = await Send(new ReserveCreditsCommand(userId, Guid.CreateVersion7(), 2));
        await Send(new DebitReservedCreditsCommand(userId, reserved.ReservationId));

        await Assert.ThrowsAsync<CreditReservationAlreadyCompleted>(() => Send(new RefundReservedCreditsCommand(userId, reserved.ReservationId)));
        await Assert.ThrowsAsync<CreditReservationNotFound>(() => Send(new DebitReservedCreditsCommand(Guid.CreateVersion7(), reserved.ReservationId)));
    }

    // --- Mise en place ---

    private async Task<(string Access, Guid UserId)> SignUpWithWelcomeCredits()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json(HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];
        using var verify = Json(HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237612345678","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0]["cvia_at=".Length..];

        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
        var me = await GetJson(access, "/api/v1/me");
        _time.Advance(TimeSpan.FromMinutes(1));
        return (access, me.GetProperty("id").GetGuid());
    }

    private async Task<TResponse> Send<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private Task<int> Expire() =>
        _factory.Services.GetRequiredService<WelcomeBonusExpirer>().RunOnce(TestContext.Current.CancellationToken);

    /// <summary>Un jeton frais à l'heure de la fausse horloge : le test avance de 90 jours, bien au-delà de la vie d'un jeton.</summary>
    private Task<JsonElement> MyCredits(Guid userId) =>
        GetJson(CvIaApiFactory.CreateToken(userId, now: _time.GetUtcNow()), "/api/v1/me/credits");

    private static string[] Entries(JsonElement credits) =>
        credits.GetProperty("entries").EnumerateArray()
            .Select(e => $"{e.GetProperty("kind").GetString()}:{e.GetProperty("amount").GetInt32()}")
            .ToArray();

    private async Task<JsonElement> GetJson(string access, string url)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Cookie", $"cvia_at={access}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }

    private static HttpRequestMessage Json(HttpMethod method, string url, string json)
    {
        var request = new HttpRequestMessage(method, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }
}