using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-023 : la réponse du fournisseur termine le paiement, une seule fois, et seulement s'il en est le fournisseur.</summary>
public sealed class SettlePaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid PaymentId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b1");
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");

    private readonly InMemoryPaymentRepository _payments = new();
    private readonly FakeTimeProvider _time = new(Now.AddMinutes(1));
    private readonly RecordingPaymentAlerts _alerts = new();

    public SettlePaymentTests() => Seed("sim-1");

    [Fact]
    public async Task S1_a_confirmation_from_the_payment_provider_confirms_it()
    {
        var response = await Settle(PaymentOutcome.Confirmed(2_500, "XAF"));

        Assert.Equal(new SettlePaymentResponse(PaymentId, IsSettled: true), response);
        var saved = Assert.Single(_payments.Saved);
        Assert.Equal(new PaymentSettlement(PaymentStepOutcome.Confirmed, "provider:simulator", Now.AddMinutes(1)), saved.Settlement);
    }

    [Fact]
    public async Task S9_R10_a_second_answer_changes_nothing()
    {
        await Settle(PaymentOutcome.Confirmed(2_500, "XAF"));

        var again = await Settle(PaymentOutcome.Refused);

        Assert.False(again.IsSettled);
        Assert.Equal(PaymentStepOutcome.Confirmed, Assert.Single(_payments.Saved).Settlement!.Outcome);
        Assert.Equal(1, _payments.Saves);
    }

    [Fact]
    public async Task I5_a_confirmation_after_a_refusal_credits_nothing_and_is_reported()
    {
        await Settle(PaymentOutcome.Refused);

        var late = await Settle(PaymentOutcome.Confirmed(2_500, "XAF"));

        Assert.False(late.IsSettled);
        Assert.Equal(PaymentStepOutcome.Rejected, Assert.Single(_payments.Saved).Settlement!.Outcome);
        Assert.Equal([$"paid-without-credit:{PaymentId}"], _alerts.Raised);
    }

    [Theory]
    [InlineData(250, "XAF")]
    [InlineData(2_500, "XOF")]
    public async Task I5_R9_a_confirmation_of_another_amount_or_currency_is_reported(long amount, string currency)
    {
        await Settle(PaymentOutcome.Confirmed(amount, currency));

        Assert.Equal([$"paid-without-credit:{PaymentId}"], _alerts.Raised);
    }

    [Fact]
    public async Task I5_a_normal_ending_and_its_replay_report_nothing()
    {
        await Settle(PaymentOutcome.Confirmed(2_500, "XAF"));
        await Settle(PaymentOutcome.Confirmed(2_500, "XAF"));

        Assert.Empty(_alerts.Raised);
    }

    [Fact]
    public async Task R8_an_answer_about_another_provider_reference_changes_nothing_and_is_reported()
    {
        var response = await Settle(PaymentOutcome.Refused, providerRef: "sim-other");

        Assert.False(response.IsSettled);
        Assert.Equal(0, _payments.Saves);
        Assert.Equal([$"another-reference:{PaymentId}"], _alerts.Raised);
    }

    [Fact]
    public async Task N4_money_taken_under_another_reference_is_reported_as_money_without_credit()
    {
        var response = await Settle(PaymentOutcome.Confirmed(2_500, "XAF"), providerRef: "sim-other");

        Assert.False(response.IsSettled);
        Assert.Equal(0, _payments.Saves);
        Assert.Equal([$"paid-without-credit:{PaymentId}"], _alerts.Raised);
    }

    [Fact]
    public async Task N2_an_answer_received_before_the_reference_is_recorded_ends_nothing()
    {
        Seed(providerRef: null);

        var response = await Settle(PaymentOutcome.Refused);

        Assert.False(response.IsSettled);
        Assert.Equal(0, _payments.Saves);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sim-1")]
    public async Task R14_our_own_ending_needs_no_reference(string? recorded)
    {
        Seed(recorded);

        Assert.True((await Settle(PaymentOutcome.Refused, providerRef: null)).IsSettled);
    }

    [Fact]
    public async Task R8_another_provider_cannot_settle_the_payment()
    {
        await Assert.ThrowsAsync<PaymentNotFound>(() => Settle(PaymentOutcome.Confirmed(2_500, "XAF"), provider: "campay"));
        Assert.Equal(0, _payments.Saves);
    }

    [Fact]
    public async Task An_unknown_payment_is_not_found()
    {
        await Assert.ThrowsAsync<PaymentNotFound>(() =>
            new SettlePaymentHandler(_payments, _alerts, _time).Handle(
                new SettlePaymentCommand(Guid.CreateVersion7(), "simulator", "sim-1", PaymentOutcome.Refused, "provider:simulator"),
                TestContext.Current.CancellationToken));
    }

    private void Seed(string? providerRef) =>
        _payments.Seed(new PaymentSnapshot(
            PaymentId, Guid.CreateVersion7(), UserId, new PaymentPack(Guid.CreateVersion7(), 30, 2_500, "XAF"), PaymentMethod.MtnMomo,
            "simulator", "key-1", providerRef, Now, Settlement: null, Version: 1));

    private Task<SettlePaymentResponse> Settle(PaymentOutcome outcome, string provider = "simulator", string? providerRef = "sim-1") =>
        new SettlePaymentHandler(_payments, _alerts, _time).Handle(
            new SettlePaymentCommand(PaymentId, provider, providerRef, outcome, $"provider:{provider}"), TestContext.Current.CancellationToken);
}