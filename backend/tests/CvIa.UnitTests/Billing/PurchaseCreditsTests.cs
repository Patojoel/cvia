using CvIa.Application.Billing.Commands.PurchaseCredits;
using CvIa.Application.Billing.Subscribers;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Payments;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-023 : un paiement confirmé ajoute les crédits du pack, sans échéance.</summary>
public sealed class PurchaseCreditsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid PaymentId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b1");

    [Fact]
    public async Task S1_R12_the_credits_of_a_confirmed_payment_are_added_to_the_balance()
    {
        var accounts = new InMemoryCreditAccountRepository();
        accounts.Seed(UserId, 5);

        var response = await new PurchaseCreditsHandler(accounts, new SequentialIdGenerator(), new FakeTimeProvider(Now))
            .Handle(new PurchaseCreditsCommand(UserId, PaymentId, 30), TestContext.Current.CancellationToken);

        Assert.Equal(new PurchaseCreditsResponse(UserId, 30), response);
        Assert.Equal(35, accounts.BalanceOf(UserId));
        var entry = Assert.Single(accounts.Entries);
        Assert.Equal(CreditEntryKind.Purchase, entry.Kind);
        Assert.Equal(PaymentId, entry.SourceId);
        Assert.Null(entry.ExpiresAt);
    }

    [Theory]
    [InlineData(30, 35, 0)]
    [InlineData(10, 35, 20)]
    public async Task UC076_R9_a_late_confirmation_only_adds_what_the_support_has_not_given(int corrected, int balance, int added)
    {
        var accounts = new InMemoryCreditAccountRepository();
        accounts.Seed(UserId, 5 + corrected);
        accounts.SeedEntry(new CreditEntry(Guid.CreateVersion7(), UserId, CreditEntryKind.Adjustment, corrected, Now, ExpiresAt: null, PaymentId));

        var response = await new PurchaseCreditsHandler(accounts, new SequentialIdGenerator(), new FakeTimeProvider(Now))
            .Handle(new PurchaseCreditsCommand(UserId, PaymentId, 30), TestContext.Current.CancellationToken);

        Assert.Equal((balance, added), (accounts.BalanceOf(UserId), response.Credits));
        Assert.Equal(added, accounts.Entries.Where(e => e.Kind == CreditEntryKind.Purchase).Sum(e => e.Amount));
    }

    [Fact]
    public async Task R10_the_credits_of_a_payment_asked_twice_are_added_once()
    {
        var accounts = new InMemoryCreditAccountRepository();
        accounts.Seed(UserId, 5);
        var handler = new PurchaseCreditsHandler(accounts, new SequentialIdGenerator(), new FakeTimeProvider(Now));
        await handler.Handle(new PurchaseCreditsCommand(UserId, PaymentId, 30), TestContext.Current.CancellationToken);

        var again = await handler.Handle(new PurchaseCreditsCommand(UserId, PaymentId, 30), TestContext.Current.CancellationToken);

        Assert.Equal((35, 0), (accounts.BalanceOf(UserId), again.Credits));
        Assert.Single(accounts.Entries);
    }

    [Fact]
    public async Task S1_a_first_purchase_opens_the_credit_account()
    {
        var accounts = new InMemoryCreditAccountRepository();

        await new PurchaseCreditsHandler(accounts, new SequentialIdGenerator(), new FakeTimeProvider(Now))
            .Handle(new PurchaseCreditsCommand(UserId, PaymentId, 30), TestContext.Current.CancellationToken);

        Assert.Equal(30, accounts.BalanceOf(UserId));
    }

    [Fact]
    public async Task R8_a_confirmed_payment_asks_for_its_credits()
    {
        var dispatcher = new RecordingCommandDispatcher { Answer = _ => new PurchaseCreditsResponse(UserId, 30) };

        await new WhenPaymentConfirmed(dispatcher).Handle(new PaymentConfirmed(PaymentId, UserId, 30, Now), TestContext.Current.CancellationToken);

        Assert.Equal(new PurchaseCreditsCommand(UserId, PaymentId, 30), Assert.Single(dispatcher.Sent));
    }

    [Fact]
    public void R10_the_consumer_name_is_a_stable_key_of_processed_events()
    {
        Assert.Equal("billing.credit_purchase", new WhenPaymentConfirmed(new RecordingCommandDispatcher()).Name);
    }
}