using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-020 : le compte de crédits reçoit les crédits de bienvenue dans son grand livre.</summary>
public sealed class CreditAccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid EntryId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e1");

    [Fact]
    public void S1_R4_welcome_credits_are_added_with_an_expiry_90_days_later_and_raise_the_balance()
    {
        var account = CreditAccount.Open(UserId);

        account.GrantWelcomeBonus(EntryId, 5, Now);

        Assert.Equal(5, account.Available);
        var entry = Assert.Single(account.NewEntries);
        Assert.Equal(
            new CreditEntry(EntryId, UserId, CreditEntryKind.WelcomeBonus, 5, Now, new DateTimeOffset(2027, 3, 21, 10, 0, 0, TimeSpan.Zero)),
            entry);
    }

    [Fact]
    public void S2_an_account_that_already_holds_credits_adds_the_welcome_credits_to_them()
    {
        var account = CreditAccount.Restore(UserId, available: 3, version: 2);

        account.GrantWelcomeBonus(EntryId, 5, Now);

        Assert.Equal(8, account.Available);
        Assert.Single(account.NewEntries);
        Assert.False(account.IsNew);
    }

    [Fact]
    public void UC121_R5_a_spending_is_reserved_and_debited_at_once()
    {
        var account = CreditAccount.Restore(UserId, available: 5, version: 1);

        var reservation = account.Spend(Guid.CreateVersion7(), EntryId, Guid.CreateVersion7(), 5, Now);

        Assert.Equal((0, CreditReservationOutcome.Debited), (account.Available, reservation.Completion!.Outcome));
        Assert.Equal((CreditEntryKind.Debit, -5), (Assert.Single(account.NewEntries).Kind, account.NewEntries[0].Amount));
    }

    [Fact]
    public void UC121_R3_a_balance_one_credit_short_spends_nothing()
    {
        var account = CreditAccount.Restore(UserId, available: 4, version: 1);

        Assert.Throws<InsufficientCredits>(() => account.Spend(Guid.CreateVersion7(), EntryId, Guid.CreateVersion7(), 5, Now));
        Assert.Equal(4, account.Available);
        Assert.Empty(account.NewEntries);
        Assert.Empty(account.NewReservations);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void R6_a_welcome_grant_is_always_a_positive_amount(int credits)
    {
        var account = CreditAccount.Open(UserId);

        Assert.Throws<ArgumentOutOfRangeException>(() => account.GrantWelcomeBonus(EntryId, credits, Now));
        Assert.Equal(0, account.Available);
        Assert.Empty(account.NewEntries);
    }

    [Fact]
    public void UC023_S1_R12_purchased_credits_are_added_without_expiry_and_point_to_their_payment()
    {
        var paymentId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b1");
        var account = CreditAccount.Restore(UserId, available: 5, version: 1);

        account.Purchase(EntryId, 30, paymentId, Now);

        Assert.Equal(35, account.Available);
        Assert.Equal(
            new CreditEntry(EntryId, UserId, CreditEntryKind.Purchase, 30, Now, ExpiresAt: null, SourceId: paymentId),
            Assert.Single(account.NewEntries));
    }

    [Fact]
    public void UC023_a_purchase_is_always_a_positive_amount()
    {
        var account = CreditAccount.Open(UserId);

        Assert.Throws<ArgumentOutOfRangeException>(() => account.Purchase(EntryId, 0, Guid.CreateVersion7(), Now));
    }

    [Fact]
    public void R8_a_balance_is_never_restored_below_zero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreditAccount.Restore(UserId, available: -1, version: 0));
    }
}