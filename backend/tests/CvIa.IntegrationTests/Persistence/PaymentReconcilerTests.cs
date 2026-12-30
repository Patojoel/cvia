using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Payments;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-023 R8, R11 : la relance d'état ne se laisse ni arrêter ni affamer.</summary>
public sealed class PaymentReconcilerTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string StandardPackId = "0193f2c0-0000-7000-8000-000000000002";

    private readonly FakeProvider _provider = new();
    private readonly RecordedPaymentAlerts _alerts = new();
    private Func<Task>? _onceLoaded;
    private int _debitsCrossing;
    private readonly Guid _userId = Guid.CreateVersion7();
    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero), services =>
        {
            services.RemoveAll<IPaymentProviders>();
            services.AddSingleton<IPaymentProviders>(_provider);
            services.RemoveAll<IPaymentAlerts>();
            services.AddSingleton<IPaymentAlerts>(_alerts);
            services.RemoveAll<IPaymentRepository>();
            services.AddScoped<IPaymentRepository>(provider =>
                new OvertakenRepository(ActivatorUtilities.CreateInstance<EfPaymentRepository>(provider), this));
            services.RemoveAll<ICreditAccountRepository>();
            services.AddScoped<ICreditAccountRepository>(provider =>
                new CrossedAccounts(ActivatorUtilities.CreateInstance<EfCreditAccountRepository>(provider), this));
        });
        await _api.Sql($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{_userId}', 'CM', 'fr', NULL, 0)");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task R11_a_timeout_on_one_payment_does_not_stop_the_round()
    {
        await InsertPayment("08:00");
        await InsertPayment("08:01");
        var calls = 0;
        _provider.Answer = _ => calls++ == 0 ? throw new TaskCanceledException("délai") : PaymentOutcome.Confirmed(2_500, "XAF");

        Assert.Equal(1, await Round());
    }

    [Fact]
    public async Task R11_older_payments_without_answer_do_not_starve_the_others()
    {
        for (var minute = 0; minute < 25; minute++)
        {
            await InsertPayment($"08:{minute:00}");
        }

        var answered = await InsertPayment("08:30");
        _provider.Answer = paymentId => paymentId == answered ? PaymentOutcome.Confirmed(2_500, "XAF") : null;

        var settled = 0;
        for (var round = 0; settled == 0 && round < 60; round++)
        {
            settled += await Round();
        }

        Assert.Equal(1, settled);
    }

    [Fact]
    public async Task N1_money_taken_after_a_refusal_is_found_without_a_webhook_and_credits_nothing()
    {
        var refused = await InsertPayment("08:00", outcome: "rejected");
        _provider.Answer = _ => PaymentOutcome.Confirmed(2_500, "XAF");

        Assert.Equal(0, await Round());

        Assert.Equal([refused], _alerts.PaidWithoutCreditFor);
        Assert.Equal(0, await _api.Db(db => db.CreditEntries.CountAsync(e => e.UserId == _userId, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task N1_refused_payments_are_asked_again_far_less_often_than_the_others()
    {
        await InsertPayment("08:00", outcome: "rejected");
        await InsertPayment("08:01", outcome: "confirmed");
        var calls = 0;
        _provider.Answer = _ =>
        {
            calls++;
            return PaymentOutcome.Refused;
        };

        await Round();
        await Round();
        Assert.Equal(1, calls);

        _api.Time.Advance(TimeSpan.FromMinutes(10));
        await Round();
        Assert.Equal(2, calls);
        Assert.Empty(_alerts.PaidWithoutCreditFor);
    }

    [Fact]
    public async Task N3_a_confirmation_overtaken_by_a_refusal_is_reported_instead_of_lost()
    {
        var paymentId = await InsertPayment("08:00");
        _onceLoaded = () => Settle(paymentId, providerRef: null, PaymentOutcome.Refused);

        await Settle(paymentId, FakeProvider.ReferenceOf(paymentId), PaymentOutcome.Confirmed(2_500, "XAF"));

        Assert.Equal([paymentId], _alerts.PaidWithoutCreditFor);
    }

    /// <summary>L'événement de confirmation s'est perdu : le candidat a payé et n'a rien reçu.</summary>
    [Fact]
    public async Task R10_a_confirmed_payment_still_without_credits_after_15_minutes_gets_them_once()
    {
        var paymentId = await InsertPayment("08:00", outcome: "confirmed");

        await Round();
        _api.Time.Advance(TimeSpan.FromMinutes(10));
        await Round();

        Assert.Equal(30, await Credits());
        Assert.Equal([paymentId], _alerts.CreditedLateFor);
        Assert.Empty(_alerts.PaidWithoutCreditFor);
    }

    [Fact]
    public async Task R10_a_payment_confirmed_a_moment_ago_waits_for_its_own_event()
    {
        await InsertPayment("08:50", outcome: "confirmed");

        await Round();

        Assert.Equal(0, await Credits());
    }

    [Fact]
    public async Task UC076_R9_a_confirmed_payment_already_corrected_by_the_support_is_left_alone()
    {
        var paymentId = await InsertPayment("08:00", outcome: "confirmed");
        await _api.Sql($"""
            INSERT INTO credit_entries (id, user_id, kind, amount, source_id, expires_at, created_at)
                VALUES ('{Guid.CreateVersion7()}', '{_userId}', 'adjustment', 30, '{paymentId}', NULL, '2026-12-26 08:30:00+00')
            """);

        await Round();

        Assert.Equal(30, await Credits());
        Assert.Empty(_alerts.CreditedLateFor);
    }

    /// <summary>Perdre une course n'est pas une perte d'argent : le support ne doit rien ajouter à la main.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task R10_missing_credits_that_cross_other_writes_are_given_once_without_a_false_alarm(int crossings)
    {
        await _api.Sql($"INSERT INTO credit_balances (user_id, available, version, offered) VALUES ('{_userId}', 0, 1, 0)");
        await InsertPayment("08:00", outcome: "confirmed");
        _debitsCrossing = crossings;

        await Round();
        _api.Time.Advance(TimeSpan.FromMinutes(10));
        await Round();

        Assert.Equal(30, await Credits());
        Assert.Empty(_alerts.PaidWithoutCreditFor);
    }

    [Fact]
    public async Task R15_the_print_of_a_payer_number_is_forgotten_after_an_hour()
    {
        var (old, recent) = (await InsertPayment("08:00"), await InsertPayment("08:01"));
        await _api.Sql($"""
            INSERT INTO payer_requests (payment_id, user_id, payer_fingerprint, requested_at)
                VALUES ('{old}', '{_userId}', sha256('a'), '2026-12-26 08:00:00+00'), ('{recent}', '{_userId}', sha256('a'), '2026-12-26 08:01:00+00')
            """);

        await Round();

        Assert.Equal([recent], await _api.Db(db => db.PayerRequests.Select(r => r.PaymentId).ToListAsync(TestContext.Current.CancellationToken)));
    }

    private Task<int> Credits() =>
        _api.Db(db => db.CreditEntries.Where(e => e.UserId == _userId).SumAsync(e => e.Amount, TestContext.Current.CancellationToken));

    private async Task Settle(Guid paymentId, string? providerRef, PaymentOutcome outcome)
    {
        await using var scope = _api.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
            .Send(new SettlePaymentCommand(paymentId, "fake", providerRef, outcome, "test"), TestContext.Current.CancellationToken);
    }

    private Task<int> Round() => _api.Factory.Services.GetRequiredService<PaymentReconciler>().RunOnce(TestContext.Current.CancellationToken);

    private async Task<Guid> InsertPayment(string requestedAt, string? outcome = null)
    {
        var paymentId = Guid.CreateVersion7();
        var stateId = Guid.CreateVersion7();
        await _api.Sql($"""
            INSERT INTO payments (id, user_id, pack_id, credits, amount_minor, currency, version)
                VALUES ('{paymentId}', '{_userId}', '{StandardPackId}', 30, 2500, 'XAF', 0);
            INSERT INTO payment_states (id, user_id, payment_id, step, requested_at)
                VALUES ('{stateId}', '{_userId}', '{paymentId}', 'paid', '2026-12-26 {requestedAt}:00+00');
            INSERT INTO payment_collections (state_id, user_id, provider, method, idempotency_key)
                VALUES ('{stateId}', '{_userId}', 'fake', 'mtn_momo', '{stateId:N}');
            INSERT INTO payment_launches (state_id, user_id, provider, provider_ref)
                VALUES ('{stateId}', '{_userId}', 'fake', 'ref-{paymentId:N}');
            """);
        if (outcome is not null)
        {
            await _api.Sql($"""
                INSERT INTO payment_completed_steps (state_id, user_id, payment_id, step, outcome, completed_by, completed_at)
                    VALUES ('{stateId}', '{_userId}', '{paymentId}', 'paid', '{outcome}', 'test', '2026-12-26 {requestedAt}:30+00');
                """);
        }

        return paymentId;
    }

    private sealed class FakeProvider : IPaymentProvider, IPaymentProviders
    {
        public Func<Guid, PaymentOutcome?> Answer { get; set; } = _ => null;

        public string Name => "fake";

        public static string ReferenceOf(Guid paymentId) => $"ref-{paymentId:N}";

        public IPaymentProvider? Find(string name) => name == Name ? this : null;

        public Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken) =>
            Task.FromResult(Answer(paymentId));

        public Task<bool> IsActivated(string countryCode, PaymentMethod method, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<string> Prepare(PaymentCollectionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task Charge(PaymentCollectionRequest request, string providerRef, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<PaymentNotification?> ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    /// <summary>La vraie base ; juste après une lecture, une autre fin peut passer devant (une seule fois).</summary>
    private sealed class OvertakenRepository(EfPaymentRepository inner, PaymentReconcilerTests test) : IPaymentRepository
    {
        public async Task<Payment?> FindForSettlement(Guid paymentId, CancellationToken cancellationToken)
        {
            var payment = await inner.FindForSettlement(paymentId, cancellationToken);
            if (Interlocked.Exchange(ref test._onceLoaded, null) is { } overtake)
            {
                await overtake();
            }

            return payment;
        }

        public Task<Payment?> FindByIdempotencyKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken) =>
            inner.FindByIdempotencyKey(userId, idempotencyKey, cancellationToken);

        public Task<int?> CreditsOf(Guid userId, Guid paymentId, CancellationToken cancellationToken) => inner.CreditsOf(userId, paymentId, cancellationToken);

        public Task WaitForTurn(Guid userId, CancellationToken cancellationToken) => inner.WaitForTurn(userId, cancellationToken);

        public Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
            inner.HasPendingSince(userId, since, cancellationToken);

        public Task Save(Payment payment, CancellationToken cancellationToken) => inner.Save(payment, cancellationToken);
    }

    /// <summary>La vraie base ; après la lecture du solde, une autre écriture passe devant, autant de fois que demandé.</summary>
    private sealed class CrossedAccounts(EfCreditAccountRepository inner, PaymentReconcilerTests test) : ICreditAccountRepository
    {
        public async Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken)
        {
            var account = await inner.Find(userId, cancellationToken);
            if (Interlocked.Decrement(ref test._debitsCrossing) >= 0)
            {
                await test._api.Sql($"UPDATE credit_balances SET version = version + 1 WHERE user_id = '{userId}'");
            }

            return account;
        }

        public Task<CreditReservation?> FindReservation(Guid userId, Guid reservationId, CancellationToken cancellationToken) =>
            inner.FindReservation(userId, reservationId, cancellationToken);

        public Task<CreditReservation?> FindReservationFor(Guid userId, Guid sourceId, CancellationToken cancellationToken) =>
            inner.FindReservationFor(userId, sourceId, cancellationToken);

        public Task<CreditAdjustment?> FindAdjustment(Guid adminId, string idempotencyKey, CancellationToken cancellationToken) =>
            inner.FindAdjustment(adminId, idempotencyKey, cancellationToken);

        public Task<int> CreditsFrom(Guid userId, CreditEntryKind kind, Guid sourceId, CancellationToken cancellationToken) =>
            inner.CreditsFrom(userId, kind, sourceId, cancellationToken);

        public Task<int> AddedBy(Guid adminId, DateTimeOffset since, CancellationToken cancellationToken) => inner.AddedBy(adminId, since, cancellationToken);

        public Task<IReadOnlyList<CreditEntry>> OpenOfferedLots(Guid userId, CancellationToken cancellationToken) =>
            inner.OpenOfferedLots(userId, cancellationToken);

        public Task Save(CreditAccount account, CancellationToken cancellationToken) => inner.Save(account, cancellationToken);
    }
}