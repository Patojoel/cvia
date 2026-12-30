using CvIa.Application.Billing.Commands.RecordPaymentLaunch;
using CvIa.Application.Billing.Commands.RequestPayment;
using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-023 : lancer une recharge. Le pack est relu en base, le prix figé, et un seul encaissement part.</summary>
public sealed class StartPaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid StandardId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");
    private static readonly PaymentPack Standard = new(StandardId, 30, 2_500, "XAF");

    private readonly RecordingQueryDispatcher _queries = new();
    private readonly InMemoryPaymentCatalog _catalog = new();
    private readonly InMemoryPaymentRepository _payments = new();
    private readonly InMemoryPayerRequests _payers = new();
    private readonly RecordingPaymentProvider _provider = new();
    private readonly FakeTimeProvider _time = new(Now);
    private string? _phoneNumber = "+237612345678";

    public StartPaymentTests()
    {
        _queries.Answer = query => query switch
        {
            GetMeQuery => new MeReadModel(UserId, "CM", "fr", _phoneNumber, null, false, false, false),
            ListActiveCountriesQuery => (IReadOnlyList<CountryReadModel>)[new CountryReadModel("CM", "+237", 9, ["sms"], "fr")],
            _ => throw new InvalidOperationException(query.GetType().Name),
        };
        _catalog.Packs[(StandardId, "CM")] = Standard;
        _catalog.Providers[("CM", PaymentMethod.MtnMomo)] = "simulator";
    }

    [Fact]
    public async Task S1_R2_R3_starts_a_collection_of_the_pack_price_read_in_base_and_keeps_it()
    {
        var response = await Start();

        var request = Assert.Single(_provider.Requested);
        Assert.Equal(response.PaymentId, request.PaymentId);
        Assert.Equal(2_500, request.AmountMinor);
        Assert.Equal("XAF", request.Currency);
        Assert.Equal(PaymentMethod.MtnMomo, request.Method);
        Assert.Equal("+237699887766", request.PayerPhoneNumber);

        var saved = Assert.Single(_payments.Saved);
        Assert.Equal(Standard, saved.Pack);
        Assert.Equal($"ref-{response.PaymentId:N}", saved.ProviderRef);
        Assert.Equal("simulator", saved.Provider);
        Assert.Equal(new StartPaymentResponse(response.PaymentId, "mtn_momo", 30, 2_500, "XAF", Now, Now.AddMinutes(10)), response);
    }

    [Fact]
    public async Task S2_R1_an_account_without_a_verified_number_cannot_pay()
    {
        _phoneNumber = null;

        await Assert.ThrowsAsync<PhoneNumberRequired>(() => Start());
        Assert.Empty(_provider.Requested);
    }

    [Fact]
    public async Task S3_R2_a_pack_that_is_not_one_of_the_account_country_is_not_found()
    {
        _catalog.Packs.Clear();
        _catalog.Packs[(StandardId, "SN")] = Standard;

        await Assert.ThrowsAsync<CreditPackNotFound>(() => Start());
        Assert.Empty(_provider.Requested);
    }

    [Fact]
    public async Task UC079_R2_a_withdrawn_pack_is_unavailable()
    {
        _catalog.Packs.Clear();
        _catalog.Withdrawn.Add((StandardId, "CM"));

        await Assert.ThrowsAsync<CreditPackUnavailable>(() => Start());
        Assert.Empty(_provider.Requested);
    }

    [Fact]
    public async Task S4_R4_a_method_closed_in_the_account_country_is_refused()
    {
        await Assert.ThrowsAsync<PaymentMethodUnavailable>(() => Start(method: PaymentMethod.OrangeMoney));
        Assert.Empty(_provider.Requested);
    }

    [Theory]
    [InlineData("69988776")]
    [InlineData("6998877660")]
    [InlineData("69988776a")]
    [InlineData("+23769988")]
    public async Task S5_R5_a_payer_number_must_follow_the_national_format_of_the_country(string payer)
    {
        await Assert.ThrowsAsync<PayerNumberInvalid>(() => Start(payer: payer));
        Assert.Empty(_provider.Requested);
    }

    [Fact]
    public async Task S6_R6_a_second_payment_is_refused_while_one_waits()
    {
        await Start(key: "key-1");

        _time.Advance(TimeSpan.FromMinutes(9));
        await Assert.ThrowsAsync<PaymentAlreadyPending>(() => Start(key: "key-2"));

        _time.Advance(TimeSpan.FromMinutes(1));
        await Start(key: "key-3");
        Assert.Equal(2, _provider.Requested.Count);
    }

    [Fact]
    public async Task S7_R7_the_same_key_replayed_returns_the_same_payment_without_a_second_collection()
    {
        var first = await Start();
        _time.Advance(TimeSpan.FromSeconds(30));

        var replay = await Start();

        Assert.Equal(first, replay);
        Assert.Single(_provider.Requested);
        Assert.Equal(2, _payments.Saves);
    }

    [Fact]
    public async Task S7_R7_the_same_key_for_another_method_is_refused()
    {
        _catalog.Providers[("CM", PaymentMethod.OrangeMoney)] = "simulator";
        await Start();

        await Assert.ThrowsAsync<IdempotencyKeyReused>(() => Start(method: PaymentMethod.OrangeMoney));
    }

    [Fact]
    public async Task S13_R14_an_unavailable_provider_fails_the_payment_and_lets_another_one_start()
    {
        _provider.IsDown = true;

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Start(key: "key-1"));

        var failed = Assert.Single(_payments.Saved);
        Assert.Null(failed.ProviderRef);
        Assert.Equal(PaymentStepOutcome.Rejected, failed.Settlement?.Outcome);
        Assert.Equal("launch:unavailable", failed.Settlement?.CompletedBy);

        _provider.IsDown = false;
        await Start(key: "key-2");
    }

    [Fact]
    public async Task I1_the_payment_is_saved_before_the_collection_is_requested()
    {
        _provider.OnRequest = request => Assert.Contains(_payments.Saved, p => p.Id == request.PaymentId && p.ProviderRef is null);

        var response = await Start();

        Assert.Equal($"ref-{response.PaymentId:N}", Assert.Single(_payments.Saved).ProviderRef);
        Assert.Collection(
            _commands.Sent,
            sent => Assert.IsType<RequestPaymentCommand>(sent),
            sent => Assert.IsType<RecordPaymentLaunchCommand>(sent));
    }

    [Fact]
    public async Task I3_the_reference_is_recorded_before_the_phone_is_asked()
    {
        var asked = false;
        _provider.OnCharge = request =>
        {
            asked = true;
            Assert.Equal($"ref-{request.PaymentId:N}", Assert.Single(_payments.Saved).ProviderRef);
        };

        await Start();

        Assert.True(asked);
    }

    [Fact]
    public async Task I3_a_reference_that_cannot_be_recorded_charges_nothing_and_fails_the_payment()
    {
        _payments.FailsOnLaunch = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Start());

        Assert.Empty(_provider.Requested);
        Assert.Equal(PaymentStepOutcome.Rejected, Assert.Single(_payments.Saved).Settlement?.Outcome);
    }

    [Fact]
    public async Task R13_a_charge_clearly_refused_fails_the_payment()
    {
        _provider.RefusesCharge = true;

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Start());

        var failed = Assert.Single(_payments.Saved);
        Assert.Equal(PaymentStepOutcome.Rejected, failed.Settlement?.Outcome);
        Assert.NotNull(failed.ProviderRef);
    }

    [Fact]
    public async Task R11_the_charge_is_not_interrupted_when_the_caller_gives_up()
    {
        await Start();

        Assert.False(_provider.ChargeToken.CanBeCanceled);
    }

    [Fact]
    public void The_payer_number_never_shows_when_a_collection_is_printed()
    {
        var request = new PaymentCollectionRequest(Guid.CreateVersion7(), 2_500, "XAF", "CM", PaymentMethod.MtnMomo, "+237699887766");

        Assert.DoesNotContain("699887766", request.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task R14_a_provider_named_in_base_but_not_plugged_in_is_unavailable()
    {
        _catalog.Providers[("CM", PaymentMethod.MtnMomo)] = "campay";

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Start());
        Assert.Empty(_payments.Saved);
    }

    [Fact]
    public async Task R15_a_number_already_asked_five_times_in_the_hour_is_refused_and_nothing_is_kept()
    {
        _payers.Seed("+237699887766", [.. Enumerable.Range(1, 5).Select(i => Now.AddMinutes(-i))]);

        await Assert.ThrowsAsync<PayerNumberLimitReached>(() => Start());

        Assert.Empty(_payments.Saved);
        Assert.Empty(_provider.Requested);
    }

    [Fact]
    public async Task R15_each_payment_counts_for_the_number_that_pays_and_a_replay_does_not_count_twice()
    {
        await Start();
        await Start();

        Assert.Equal([Now], _payers.MadeTo("+237699887766"));
    }

    [Theory]
    [InlineData(30, 2_000)]
    [InlineData(35, 2_500)]
    public async Task UC078_R4_a_pack_that_changed_since_it_was_shown_is_not_paid(int shownCredits, long shownPrice)
    {
        await Assert.ThrowsAsync<CreditPackChanged>(() => Start(shownCredits: shownCredits, shownPrice: shownPrice));

        Assert.Empty(_payments.Saved);
        Assert.Empty(_provider.Requested);
    }

    private readonly HandlersCommandDispatcher _commands = new();
    private readonly SequentialIdGenerator _ids = new();

    private Task<StartPaymentResponse> Start(string key = "key-1", PaymentMethod method = PaymentMethod.MtnMomo, string payer = "699887766", int shownCredits = 30, long shownPrice = 2_500)
    {
        _commands
            .Register(new RequestPaymentHandler(_queries, _catalog, _payments, _payers, _provider, _ids, _time))
            .Register(new RecordPaymentLaunchHandler(_payments))
            .Register(new SettlePaymentHandler(_payments, new RecordingPaymentAlerts(), _time));
        return new StartPaymentHandler(_commands, _provider)
            .Handle(new StartPaymentCommand(UserId, key, StandardId, shownCredits, shownPrice, method, payer), TestContext.Current.CancellationToken);
    }
}