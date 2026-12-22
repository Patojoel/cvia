using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-023 : un paiement fige le pack, attend le fournisseur, et ne se termine qu'une fois.</summary>
public sealed class PaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid PaymentId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b1");
    private static readonly Guid StateId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b2");
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly PaymentPack Standard = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1"), 30, 2_500, "XAF");

    [Fact]
    public void R3_a_requested_payment_keeps_the_pack_price_and_credits_it_was_created_with()
    {
        var payment = Request();

        Assert.True(payment.IsNew);
        Assert.Equal(Standard, payment.Pack);
        Assert.Equal(PaymentMethod.MtnMomo, payment.Method);
        Assert.Equal("simulator", payment.Provider);
        Assert.Equal(Now, payment.RequestedAt);
        Assert.Null(payment.Settlement);
        Assert.Empty(payment.PullEvents());
    }

    [Fact]
    public void R11_a_payment_is_pending_for_10_minutes_then_no_longer()
    {
        var payment = Request();

        Assert.True(payment.IsPendingAt(Now.AddMinutes(9).AddSeconds(59)));
        Assert.False(payment.IsPendingAt(Now.AddMinutes(10)));
    }

    [Fact]
    public void S1_R8_a_confirmation_of_the_frozen_amount_confirms_it_and_announces_the_credits()
    {
        var payment = Request();

        var settled = payment.Settle(PaymentOutcome.Confirmed(2_500, "XAF"), "provider:simulator", Now.AddMinutes(1));

        Assert.True(settled);
        Assert.Equal(new PaymentSettlement(PaymentStepOutcome.Confirmed, "provider:simulator", Now.AddMinutes(1)), payment.Settlement);
        Assert.True(payment.IsNewlySettled);
        var announced = Assert.IsType<PaymentConfirmed>(Assert.Single(payment.PullEvents()));
        Assert.Equal(new PaymentConfirmed(PaymentId, UserId, 30, Now.AddMinutes(1)), announced);
        Assert.False(payment.IsPendingAt(Now.AddMinutes(1)));
    }

    [Theory]
    [InlineData(250, "XAF")]
    [InlineData(2_500, "XOF")]
    public void S8_R9_a_confirmation_of_another_amount_or_currency_is_a_failure_and_credits_nothing(long amount, string currency)
    {
        var payment = Request();

        var settled = payment.Settle(PaymentOutcome.Confirmed(amount, currency), "provider:simulator", Now.AddMinutes(1));

        Assert.True(settled);
        Assert.Equal(PaymentStepOutcome.Rejected, payment.Settlement!.Outcome);
        Assert.Empty(payment.PullEvents());
    }

    [Fact]
    public void S11_R13_a_refusal_is_a_failure_and_credits_nothing()
    {
        var payment = Request();

        payment.Settle(PaymentOutcome.Refused, "provider:simulator", Now.AddMinutes(1));

        Assert.Equal(PaymentStepOutcome.Rejected, payment.Settlement!.Outcome);
        Assert.Empty(payment.PullEvents());
    }

    [Fact]
    public void S9_R10_a_settled_payment_ignores_any_later_answer()
    {
        var payment = Restore(new PaymentSettlement(PaymentStepOutcome.Confirmed, "provider:simulator", Now.AddMinutes(1)));

        var settled = payment.Settle(PaymentOutcome.Confirmed(2_500, "XAF"), "provider:simulator", Now.AddMinutes(2));

        Assert.False(settled);
        Assert.False(payment.IsNewlySettled);
        Assert.Empty(payment.PullEvents());
    }

    [Fact]
    public void S10_R11_a_late_confirmation_still_confirms_the_payment()
    {
        var payment = Restore(settlement: null);

        var settled = payment.Settle(PaymentOutcome.Confirmed(2_500, "XAF"), "provider:simulator", Now.AddMinutes(12));

        Assert.True(settled);
        Assert.Single(payment.PullEvents());
    }

    [Fact]
    public void The_provider_reference_is_kept_once_the_collection_has_started()
    {
        var payment = Request();

        payment.Started("sim-123");

        Assert.Equal("sim-123", payment.ProviderRef);
        Assert.True(payment.IsNewlyStarted);
    }

    [Fact]
    public void I1_a_collection_is_started_only_once()
    {
        var payment = Request();
        payment.Started("sim-123");

        Assert.Throws<InvalidOperationException>(() => payment.Started("sim-456"));
    }

    [Theory]
    [InlineData(0, 2_500)]
    [InlineData(30, 0)]
    public void A_pack_is_always_a_positive_number_of_credits_at_a_positive_price(int credits, long amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PaymentPack(Standard.PackId, credits, amount, "XAF"));
    }

    private static Payment Request() =>
        Payment.Request(PaymentId, StateId, UserId, Standard, PaymentMethod.MtnMomo, "simulator", "key-1", Now);

    private static Payment Restore(PaymentSettlement? settlement) =>
        Payment.Restore(new PaymentSnapshot(
            PaymentId, StateId, UserId, Standard, PaymentMethod.MtnMomo, "simulator", "key-1", "sim-123", Now, settlement, Version: 1));
}