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

    public SettlePaymentTests() =>
        _payments.Seed(new PaymentSnapshot(
            PaymentId, Guid.CreateVersion7(), UserId, new PaymentPack(Guid.CreateVersion7(), 30, 2_500, "XAF"), PaymentMethod.MtnMomo,
            "simulator", "key-1", "sim-1", Now, Settlement: null, Version: 1));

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
    public async Task R8_another_provider_cannot_settle_the_payment()
    {
        await Assert.ThrowsAsync<PaymentNotFound>(() => Settle(PaymentOutcome.Confirmed(2_500, "XAF"), provider: "campay"));
        Assert.Equal(0, _payments.Saves);
    }

    [Fact]
    public async Task An_unknown_payment_is_not_found()
    {
        await Assert.ThrowsAsync<PaymentNotFound>(() =>
            new SettlePaymentHandler(_payments, _time).Handle(
                new SettlePaymentCommand(Guid.CreateVersion7(), "simulator", PaymentOutcome.Refused, "provider:simulator"),
                TestContext.Current.CancellationToken));
    }

    private Task<SettlePaymentResponse> Settle(PaymentOutcome outcome, string provider = "simulator") =>
        new SettlePaymentHandler(_payments, _time).Handle(
            new SettlePaymentCommand(PaymentId, provider, outcome, $"provider:{provider}"), TestContext.Current.CancellationToken);
}